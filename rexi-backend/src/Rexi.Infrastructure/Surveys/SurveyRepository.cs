using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Surveys;
using Rexi.Domain.Surveys;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Surveys;

public sealed class SurveyRepository(RexiDbContext db) : ISurveyRepository
{
    public void Add(Survey survey) => db.Surveys.Add(survey);

    public Task<Survey?> GetAsync(Guid id, CancellationToken ct) => db.Surveys.Include(s => s.Options).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<Survey>> ListAsync(Guid complexId, CancellationToken ct) =>
        await db.Surveys.Include(s => s.Options).Where(s => s.ComplexId == complexId).OrderByDescending(s => s.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Survey>> ListForComplexesAsync(IReadOnlyCollection<Guid> complexIds, CancellationToken ct) =>
        await db.Surveys.Include(s => s.Options).Where(s => complexIds.Contains(s.ComplexId)).OrderByDescending(s => s.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Survey>> DueAsync(DateTimeOffset now, CancellationToken ct) =>
        await db.Surveys.Where(s => s.Status == SurveyStatus.Open && s.ClosesAt <= now).ToListAsync(ct);

    public async Task<IReadOnlyList<OptionCount>> CountsAsync(IReadOnlyCollection<Guid> surveyIds, CancellationToken ct) =>
        await db.SurveyVotes.AsNoTracking().Where(v => surveyIds.Contains(v.SurveyId))
            .GroupBy(v => new { v.SurveyId, v.OptionId }).Select(g => new OptionCount(g.Key.SurveyId, g.Key.OptionId, g.Count())).ToListAsync(ct);

    public async Task<IReadOnlyList<UnitVote>> VotesOfUnitsAsync(IReadOnlyCollection<Guid> surveyIds, IReadOnlyCollection<Guid> unitIds, CancellationToken ct) =>
        await db.SurveyVotes.AsNoTracking().Where(v => surveyIds.Contains(v.SurveyId) && unitIds.Contains(v.UnitId))
            .Select(v => new UnitVote(v.SurveyId, v.UnitId, v.OptionId)).ToListAsync(ct);

    public Task<SurveyVote?> GetVoteAsync(Guid surveyId, Guid unitId, CancellationToken ct) =>
        db.SurveyVotes.FirstOrDefaultAsync(v => v.SurveyId == surveyId && v.UnitId == unitId, ct);

    public void Add(SurveyVote vote) => db.SurveyVotes.Add(vote);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra operación (cerrar, cancelar) se adelantó sobre la misma encuesta (xmin).
            throw new ConflictException("Esta encuesta cambió mientras la actualizabas. Actualiza la lista.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Dos votos de la misma unidad a la vez: el segundo reintenta y reemplaza al primero.
            throw new ConflictException("El voto de tu unidad se estaba registrando. Intenta de nuevo.");
        }
    }
}

/// <summary>*Dato pendiente*: la notificación en la app y por correo (ver centro-notificaciones). Por ahora queda en el log.</summary>
public sealed class LogSurveyNotifier(ILogger<LogSurveyNotifier> logger) : ISurveyNotifier
{
    public Task PublishedAsync(Survey survey, int recipients, CancellationToken ct)
    {
        logger.LogInformation("Encuesta {Id} publicada: aviso a {Recipients} residentes con cuenta activa", survey.Id, recipients);
        return Task.CompletedTask;
    }

    public Task ClosedAsync(Survey survey, CancellationToken ct)
    {
        logger.LogInformation("Encuesta {Id} cerrada: resultados disponibles para los residentes", survey.Id);
        return Task.CompletedTask;
    }
}

/// <summary>Cierra cada minuto las encuestas cuya fecha de cierre llegó (*Supuesto:* una sola instancia).</summary>
public sealed class SurveyClosingWorker(IServiceScopeFactory scopes, ILogger<SurveyClosingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CloseDueSurveysCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló el cierre de encuestas vencidas");
            }
        }
    }
}
