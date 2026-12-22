using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Gate;
using Rexi.Domain.Incidents;

namespace Rexi.Application.Incidents;

/// <summary>
/// Clasifica una novedad. Primero las reglas, que no salen del servidor: si ya es urgente (gas, humo, incendio) se queda así, sin esperar a nadie.
/// Para lo demás pregunta a la IA, si está activada; si falla o tarda, vale lo que dijeron las reglas y se reintenta en segundo plano.
/// </summary>
public sealed class IncidentTriage(
    ITriageService rules, IAiTriageService ai, IIncidentRepository repo, TriageOptions options, TimeProvider clock, ILogger<IncidentTriage> logger)
{
    /// <summary>Clasifica una novedad nueva, todavía sin guardar. Nunca lanza por culpa de la clasificación.</summary>
    public async Task ClassifyAsync(Incident incident, CancellationToken ct)
    {
        var result = await ByRulesAsync(incident, ct);
        if (result?.Priority != IncidentPriority.Urgent && ai.Available && await WithinLimitAsync(incident, ct))
        {
            if (await AskAiAsync(incident, ct) is { } better) result = better;
            else incident.ScheduleTriageRetry(clock.GetUtcNow());
        }
        if (result is not null) incident.ApplySuggestion(result.Category, result.Priority, result.Explanation, result.Source);
    }

    /// <summary>Lo que responde la IA, o null si falla, tarda más del límite o contesta mal.</summary>
    public async Task<TriageResult?> AskAiAsync(Incident incident, CancellationToken ct)
    {
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(options.Timeout);
            return await ai.ClassifyAsync(
                PersonalDataFilter.Clean(incident.Description, incident.ReportedByName), PersonalDataFilter.Clean(incident.Location, incident.ReportedByName), limit.Token);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "La IA no clasificó la novedad {Code} del conjunto {ComplexId} (fallos anteriores: {Attempts})", incident.Code, incident.ComplexId, incident.TriageAttempts);
            return null;
        }
    }

    private async Task<TriageResult?> ByRulesAsync(Incident incident, CancellationToken ct)
    {
        try
        {
            return await rules.ClassifyAsync(incident.Description, incident.Location, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "No se pudo clasificar la novedad {Code}; queda sin clasificar", incident.Code);
            return null;
        }
    }

    private async Task<bool> WithinLimitAsync(Incident incident, CancellationToken ct) =>
        incident.ReportedByUserId is not { } user || await repo.CountOfUserSinceAsync(user, incident.CreatedAt.AddDays(-1), ct) < options.DailyLimit;
}

/// <summary>
/// Vuelve a pedirle a la IA la clasificación de una novedad que quedó con el respaldo. Devuelve true si conviene seguir con la siguiente, y false
/// si no hay más o la IA sigue sin responder. Se envía una vez por ámbito: cada novedad usa su propio contexto de datos.
/// </summary>
public sealed record RetryIncidentTriageCommand : IRequest<bool>;

public sealed class RetryIncidentTriageHandler(
    IIncidentRepository repo, IAiTriageService ai, IncidentTriage triage, IIncidentNotifier notifier, IGateAlertSignal alerts, TimeProvider clock)
    : IRequestHandler<RetryIncidentTriageCommand, bool>
{
    public async Task<bool> Handle(RetryIncidentTriageCommand r, CancellationToken ct)
    {
        if (!ai.Available) return false;
        var now = clock.GetUtcNow();
        if (await repo.NextTriageRetryAsync(now, ct) is not { } incident) return false;
        try
        {
            // Se aparta antes de preguntar: si otra instancia la tomó, el segundo guardado da conflicto.
            incident.ScheduleTriageRetry(now);
            await repo.SaveChangesAsync(ct);
            if (await triage.AskAiAsync(incident, ct) is not { } result) return false;

            var before = incident.Priority;
            var applied = incident.ApplyRetry(result.Category, result.Priority, result.Explanation, result.Source);
            await repo.SaveChangesAsync(ct);
            if (applied && incident.Priority == IncidentPriority.Urgent && before != IncidentPriority.Urgent)
            {
                await notifier.UrgentAsync(incident, ct);
                await alerts.ChangedAsync(incident.ComplexId, ct);
            }
        }
        catch (ConflictException)
        {
            // Alguien la clasificó, la cerró o la tomó mientras la IA respondía: manda lo que hizo la persona.
        }
        return true;
    }
}
