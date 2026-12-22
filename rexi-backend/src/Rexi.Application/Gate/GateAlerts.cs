using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Gate;

namespace Rexi.Application.Gate;

// Avisos de portería (openspec/changes/centro-notificaciones, 5.1): lo que pide acción inmediata.

/// <summary>
/// Le dice a portería, en tiempo real, que sus avisos cambiaron. Es solo una señal, sin datos: la pantalla vuelve a pedir la lista.
/// Si no llega, portería los ve al recargar, con «Actualizar» o en la consulta periódica. Nunca hace fallar la acción que la emite.
/// </summary>
public interface IGateAlertSignal
{
    Task ChangedAsync(Guid complexId, CancellationToken ct);
}

public enum GateAlertKind
{
    /// <summary>Novedad urgente sin atender.</summary>
    Incident,
    /// <summary>Entrada por urgencia en la última hora.</summary>
    Emergency,
    /// <summary>Visita puntual vigente o que empieza en la próxima hora y aún no entra.</summary>
    Visit,
}

/// <summary><c>Text</c>: lugar de la novedad, quién entró por urgencia o nombre del visitante. Sin montos ni datos de mora.</summary>
public sealed record GateAlertDto(Guid Id, GateAlertKind Kind, string Text, string? Unit, string? Plate, DateTimeOffset At);

public sealed record GateIncidentRow(Guid Id, string Code, string Location, DateTimeOffset CreatedAt);

public sealed record GetGateAlertsQuery : IRequest<Result<IReadOnlyList<GateAlertDto>>>;

/// <summary>Primero lo urgente; después, las visitas por hora de llegada.</summary>
public sealed class GetGateAlertsHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateAlertsQuery, Result<IReadOnlyList<GateAlertDto>>>
{
    /// <summary>*Supuesto:* con cuánta anticipación se avisa una visita y cuánto dura el aviso de una entrada por urgencia.</summary>
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);
    private const int Max = 20;

    public async Task<Result<IReadOnlyList<GateAlertDto>>> Handle(GetGateAlertsQuery r, CancellationToken ct)
    {
        if (user.ComplexId is not { } complexId) return Result.Failure<IReadOnlyList<GateAlertDto>>(GateErrors.NoComplex);
        var now = clock.GetUtcNow();
        var incidents = await repo.UrgentIncidentsAsync(complexId, Max, ct);
        var emergencies = (await repo.EventsAsync(complexId, now - Window, now.AddSeconds(1), ct)).Where(e => e.Kind == GateEventKind.Emergency && e.VoidedBy is null);
        var visits = await repo.ArrivingVisitsAsync(complexId, now, now + Window, Max, ct);
        var units = visits.Count == 0 ? [] : (await repo.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);
        return Result.Success<IReadOnlyList<GateAlertDto>>(
        [
            .. incidents.Select(i => new GateAlertDto(i.Id, GateAlertKind.Incident, $"{i.Code}: {i.Location}", null, null, i.CreatedAt)),
            .. emergencies.Select(e => new GateAlertDto(e.Id, GateAlertKind.Emergency, e.Who, e.UnitLabel, null, e.At)),
            .. visits.Select(v => new GateAlertDto(v.Id, GateAlertKind.Visit, v.VisitorName, units.GetValueOrDefault(v.UnitId), v.Plate, v.StartsAt)),
        ]);
    }
}
