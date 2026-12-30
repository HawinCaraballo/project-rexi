using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Visitors;
using Rexi.Domain.Gate;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Gate;

public sealed record OfflineVehicleRow(Guid Id, Guid UnitId, string Plate, bool Inside);

public sealed record OfflineVehicleDto(Guid Id, Guid UnitId, string Plate, bool Inside);

/// <summary>Rato en que la visita puede entrar.</summary>
public sealed record OfflineWindowDto(DateTimeOffset From, DateTimeOffset Until);

public sealed record OfflineVisitDto(Guid Id, Guid UnitId, string Name, string? Plate, string Code, DateTimeOffset? EnteredAt, IReadOnlyList<OfflineWindowDto> Windows);

/// <summary>
/// Lo que la caseta guarda por si se cae internet. Lo mínimo: sin documentos, teléfonos, el valor del QR ni nada de la mora.
/// </summary>
public sealed record OfflineListDto(
    DateTimeOffset DownloadedAt, DateTimeOffset ExpiresAt, IReadOnlyList<GateUnitOptionDto> Units, IReadOnlyList<OfflineVehicleDto> Vehicles, IReadOnlyList<OfflineVisitDto> Visits);

/// <summary>CU-1.09.11: la lista descargada. *Supuesto:* sirve 12 horas, un turno; la caseta la borra al vencer o al cerrar sesión.</summary>
public sealed record GetOfflineListQuery : IRequest<Result<OfflineListDto>>;

public sealed class GetOfflineListHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetOfflineListQuery, Result<OfflineListDto>>
{
    public static readonly TimeSpan Life = TimeSpan.FromHours(12);

    public async Task<Result<OfflineListDto>> Handle(GetOfflineListQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<OfflineListDto>(error);
        var until = ctx.Now + Life;
        var visits = new List<OfflineVisitDto>();
        foreach (var v in await repo.CurrentVisitsAsync(ctx.ComplexId, ctx.Now, until, ct))
        {
            // Con los visitantes bloqueados no se autoriza la entrada y la lista no lleva esa visita: así el equipo no guarda quién está en mora.
            var windows = (await ctx.ArrearsAsync(v.UnitId, ct)).BlocksVisitors
                ? []
                : VisitRules.Windows(v, ctx.Now, until).Select(w => new OfflineWindowDto(w.From, w.Until)).ToList();
            if (v.IsInside || windows.Count > 0) visits.Add(new(v.Id, v.UnitId, v.VisitorName, v.Plate, v.ShortCode, v.IsInside ? v.EnteredAt : null, windows));
        }
        return Result.Success(new OfflineListDto(
            ctx.Now, until,
            (await ctx.UnitsAsync(ct)).Select(u => new GateUnitOptionDto(u.Id, u.Label)).ToList(),
            (await repo.AuthorizedVehiclesAsync(ctx.ComplexId, ct)).Select(v => new OfflineVehicleDto(v.Id, v.UnitId, v.Plate, v.Inside)).ToList(),
            visits));
    }
}

public enum OfflineEventKind
{
    VehicleEntry,
    VehicleExit,
    VisitEntry,
    VisitExit,
    /// <summary>Visita que el residente autorizó por llamada.</summary>
    Quick,
    /// <summary>Residente que el vigilante verificó con su documento a la vista.</summary>
    Resident,
    Denied,
    Emergency,
}

/// <summary>
/// Un registro hecho sin conexión. `RefId`: el vehículo o la visita; en la salida de una visita que también se registró
/// sin conexión, el `LocalId` de su entrada. `GuardId`: quien lo registró. `At`: la hora del equipo.
/// </summary>
public sealed record OfflineEventDto(
    Guid LocalId, OfflineEventKind Kind, DateTimeOffset At, Guid? GuardId = null, Guid? RefId = null, Guid? UnitId = null,
    string? Name = null, string? Plate = null, int? DurationHours = null, string? Note = null);

/// <summary>`LocalIds`: los que ya están en la bitácora y el equipo puede borrar. `Review`: cuántos quedaron para la administración.</summary>
public sealed record OfflineSyncDto(IReadOnlyList<Guid> LocalIds, int Review);

/// <summary>
/// CU-1.09.11 y .12: sube lo registrado sin conexión. Ya pasó, así que nunca se rechaza: si hoy no se habría autorizado, queda igual
/// en la bitácora y para revisión de la administración. Repetir el envío no duplica. `SentAt`: la hora del equipo al enviar,
/// para corregir un reloj adelantado o atrasado.
/// </summary>
public sealed record SyncOfflineEventsCommand(DateTimeOffset SentAt, IReadOnlyList<OfflineEventDto>? Events) : IRequest<Result<OfflineSyncDto>>;

public sealed class SyncOfflineEventsValidator : AbstractValidator<SyncOfflineEventsCommand>
{
    public const int Max = 100;

    public SyncOfflineEventsValidator()
    {
        RuleFor(x => x.Events).NotEmpty().WithMessage("No hay registros para enviar").Must(e => e is null || e.Count <= Max).WithMessage($"Máximo {Max} registros por envío");
        RuleForEach(x => x.Events).ChildRules(e => e.RuleFor(x => x.LocalId).NotEmpty().WithMessage("Falta el id del registro"));
    }
}

public sealed class SyncOfflineEventsHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts, IGateNotifier notifier, ILogger<SyncOfflineEventsHandler> log)
    : IRequestHandler<SyncOfflineEventsCommand, Result<OfflineSyncDto>>
{
    public async Task<Result<OfflineSyncDto>> Handle(SyncOfflineEventsCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<OfflineSyncDto>(error);
        // Menos de un minuto es la demora de la red.
        var skew = ctx.Now - r.SentAt;
        if (skew.Duration() < TimeSpan.FromMinutes(1)) skew = TimeSpan.Zero;

        var guards = new Dictionary<Guid, bool> { [ctx.GuardId] = true };
        var review = 0;
        // Se avisa al final, con todo guardado.
        var added = new List<GateEvent>();
        foreach (var x in r.Events!.OrderBy(e => e.At))
        {
            var saved = await repo.EventByLocalIdAsync(ctx.ComplexId, x.LocalId, ct);
            if (saved is null)
            {
                var guard = x.GuardId ?? ctx.GuardId;
                if (!guards.TryGetValue(guard, out var known)) known = guards[guard] = await repo.BelongsToComplexAsync(guard, ctx.ComplexId, ct);
                var at = x.At + skew;
                saved = await BuildAsync(ctx, x, known ? guard : ctx.GuardId, at < ctx.Now ? at : ctx.Now, ct);
                repo.Add(saved);
                if (await repo.TrySaveNewAsync(ct)) added.Add(saved);
                else saved = await repo.EventByLocalIdAsync(ctx.ComplexId, x.LocalId, ct);
            }
            if (saved is { ReviewReason: not null, ReviewedAt: null }) review++;
        }
        log.LogInformation("Portería {ComplexId}: {Count} registros sin conexión recibidos, {Review} para revisión", ctx.ComplexId, r.Events!.Count, review);
        await alerts.ChangedAsync(ctx.ComplexId, ct);
        foreach (var e in added) await NotifyAsync(e, ct);
        return Result.Success(new OfflineSyncDto(r.Events.Select(e => e.LocalId).ToList(), review));
    }

    private async Task NotifyAsync(GateEvent e, CancellationToken ct)
    {
        if (e.Kind == GateEventKind.Emergency) await notifier.EmergencyAsync(e, ct);
        else if (e.Kind == GateEventKind.Entry && e.VisitId is { } visitId && await repo.GetVisitAsync(visitId, ct) is { } visit) await notifier.VisitArrivedAsync(e, visit, onFoot: false, ct);
        else if (e.Kind == GateEventKind.Resident && e.VehicleId is { } vehicleId && await repo.GetVehicleAsync(vehicleId, ct) is { Status: VehicleStatus.PendingApproval })
            await notifier.UnapprovedVehicleAsync(e, ct);
    }

    private async Task<GateEvent> BuildAsync(GateContext ctx, OfflineEventDto x, Guid guard, DateTimeOffset at, CancellationToken ct)
    {
        var unit = x.UnitId is { } unitId ? await ctx.UnitAsync(unitId, ct) : null;
        var name = Cut(x.Name, 80);
        var note = Cut(x.Note, 200);

        GateEvent Event(GateEventKind kind, string who, string? text, string? why = null, Guid? visitId = null, Guid? vehicleId = null) => new()
        {
            ComplexId = ctx.ComplexId, Kind = kind, Who = who, UnitId = unit?.Id, UnitLabel = unit?.Label ?? "", Note = text, VisitId = visitId, VehicleId = vehicleId,
            GuardUserId = guard, At = at, LocalId = x.LocalId, SyncedAt = ctx.Now, SyncedBy = ctx.GuardId, ReviewReason = why,
        };

        switch (x.Kind)
        {
            case OfflineEventKind.VehicleEntry or OfflineEventKind.VehicleExit:
            {
                var kind = x.Kind == OfflineEventKind.VehicleEntry ? GateEventKind.Resident : GateEventKind.Exit;
                var plate = Cut(GateText.Clean(x.Plate), 10);
                var v = x.RefId is { } id ? await repo.GetVehicleAsync(id, ct) : null;
                if (v is null || v.ComplexId != ctx.ComplexId) return Event(kind, plate ?? "Vehículo", null, "El vehículo ya no está registrado");
                unit = await ctx.UnitAsync(v.UnitId, ct);
                var why = kind == GateEventKind.Exit ? null : v.Status switch
                {
                    VehicleStatus.Deactivated => "El vehículo estaba dado de baja",
                    VehicleStatus.Rejected => "La administración había rechazado el vehículo",
                    _ => null,
                };
                return Event(kind, plate ?? v.AuthorizedPlate ?? v.Plate, null, why, vehicleId: v.Id);
            }
            case OfflineEventKind.VisitEntry or OfflineEventKind.VisitExit:
            {
                var entry = x.Kind == OfflineEventKind.VisitEntry;
                var kind = entry ? GateEventKind.Entry : GateEventKind.Exit;
                var v = x.RefId is { } id ? await VisitAsync(ctx, id, ct) : null;
                if (v is null) return Event(kind, name ?? "Visitante", null, "No se encontró la visita");
                unit = await ctx.UnitAsync(v.UnitId, ct);
                var e = Event(kind, $"{v.VisitorName} | {(v.AuthorizedByCall ? "Llamada" : "QR")}", entry && v.EndsAt is { } end ? $"Visita hasta las {GateText.Hour(end)}" : null,
                    entry ? await WhyNotAsync(ctx, v, at, ct) : null, visitId: v.Id);
                // Entró, aunque choque: cuenta como adentro hasta que se registre su salida.
                await GateMoves.RecomputeAsync(repo, v, Guid.Empty, ct, e);
                v.UpdatedAt = ctx.Now;
                return e;
            }
            case OfflineEventKind.Quick:
            {
                if (unit is null) return Event(GateEventKind.Entry, $"{name ?? "Visitante"} | Llamada", "Autorizada por llamada", "No se encontró la unidad");
                var plate = Cut(GateText.Clean(x.Plate), 10);
                var ownCar = plate is not null && await repo.IsUnitVehicleAsync(unit.Id, plate, ct);
                var hours = x.DurationHours is { } h && VisitorDefaults.Durations.Contains(h) ? h : VisitorDefaults.Durations.Min();
                var visit = await QuickVisits.NewAsync(repo, ctx.ComplexId, unit.Id, name ?? "Visitante", plate, plate is not null && !ownCar, at, hours, guard, ct);
                repo.Add(visit);
                return Event(GateEventKind.Entry, $"{visit.VisitorName} | Llamada", "Autorizada por llamada",
                    (await ctx.ArrearsAsync(unit.Id, ct)).BlocksVisitors ? VisitorsBlocked : null, visitId: visit.Id);
            }
            case OfflineEventKind.Resident:
                return Event(GateEventKind.Resident, name ?? "Residente", "Documento verificado por el vigilante", unit is null ? "No se encontró la unidad" : null);
            case OfflineEventKind.Emergency:
                return Event(GateEventKind.Emergency, $"{name ?? "Visitante"} | {(EmergencyGateEntryValidator.Reasons.Contains(note) ? note : "Otra urgencia")}", "Se avisó a la administración");
            default:
                return Event(GateEventKind.Denied, name ?? "Visitante sin registro", note);
        }
    }

    private const string VisitorsBlocked = "La unidad tenía los visitantes bloqueados";

    private async Task<Visit?> VisitAsync(GateContext ctx, Guid refId, CancellationToken ct)
    {
        var id = (await repo.EventByLocalIdAsync(ctx.ComplexId, refId, ct))?.VisitId ?? refId;
        return await repo.GetVisitAsync(id, ct) is { } v && v.ComplexId == ctx.ComplexId ? v : null;
    }

    private static async Task<string?> WhyNotAsync(GateContext ctx, Visit v, DateTimeOffset at, CancellationToken ct) => VisitRules.StatusAt(v, at) switch
    {
        VisitStatus.Cancelled => "El residente había cancelado la visita",
        VisitStatus.Expired => "El QR ya estaba vencido",
        VisitStatus.NotYetValid or VisitStatus.OutsideHours => "Entró fuera de su horario",
        _ when v.IsInside && v.EnteredAt <= at => "La visita ya estaba adentro",
        _ => (await ctx.ArrearsAsync(v.UnitId, ct)).BlocksVisitors ? VisitorsBlocked : null,
    };

    private static string? Cut(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim() is var t && t.Length > max ? t[..max] : t;
}

/// <summary>`Review`: por qué chocó.</summary>
public sealed record GateReviewDto(Guid Id, GateEventKind Kind, string Who, string Unit, DateTimeOffset At, string Review);

/// <summary>CU-1.09.12: lo que chocó al sincronizar y la administración no ha revisado.</summary>
public sealed record ListGateReviewsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<GateReviewDto>>>;

public sealed class ListGateReviewsHandler(IResidentialRepository residential, IGateRepository repo, ICurrentUser user) : IRequestHandler<ListGateReviewsQuery, Result<IReadOnlyList<GateReviewDto>>>
{
    public async Task<Result<IReadOnlyList<GateReviewDto>>> Handle(ListGateReviewsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(residential, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<GateReviewDto>>(loaded.Error!);
        return Result.Success<IReadOnlyList<GateReviewDto>>(
            (await repo.PendingReviewsAsync(request.ComplexId, ct)).Select(e => new GateReviewDto(e.Id, e.Kind, e.Who, e.UnitLabel, e.At, e.ReviewReason!)).ToList());
    }
}

/// <summary>«Marcar revisado»: sigue en la bitácora. Repetirlo no cambia nada.</summary>
public sealed record MarkGateReviewedCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class MarkGateReviewedHandler(IResidentialRepository residential, IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<MarkGateReviewedCommand, Result>
{
    public async Task<Result> Handle(MarkGateReviewedCommand r, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(residential, user, r.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure(loaded.Error!);
        var e = await repo.GetEventAsync(r.Id, ct);
        if (e is null || e.ComplexId != r.ComplexId || e.ReviewReason is null) return Result.Failure(GateErrors.NotFound);
        if (e.ReviewedAt is not null) return Result.Success();
        e.ReviewedAt = clock.GetUtcNow();
        e.ReviewedBy = user.UserId;
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}
