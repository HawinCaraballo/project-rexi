using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Visitors;
using Rexi.Domain.Gate;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Gate;

/// <summary>
/// CU-1.05.05: registrar la entrada o la salida de un vehículo residente o de una visita. Lo decide el backend otra vez:
/// si ya no está autorizada, responde 409. La entrada de una visita con vehículo ocupa un cupo; la salida lo libera.
/// </summary>
public sealed record RegisterGateMoveCommand(GateMatchType Type, Guid Id, bool Entry, Guid? LocalId = null) : IRequest<Result<GateEventDto>>;

public sealed class RegisterGateMoveHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts, ILogger<RegisterGateMoveHandler> log)
    : IRequestHandler<RegisterGateMoveCommand, Result<GateEventDto>>
{
    public async Task<Result<GateEventDto>> Handle(RegisterGateMoveCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateEventDto>(error);
        GateEvent e;
        if (r.Type == GateMatchType.Resident)
        {
            var p = (await repo.PeopleAsync(ctx.ComplexId, null, ct)).FirstOrDefault(x => x.Id == r.Id);
            if (p is null) return Result.Failure<GateEventDto>(GateErrors.NotFound);
            var match = await ctx.PersonAsync(p, ct);
            e = Event(ctx, r.Entry ? GateEventKind.Resident : GateEventKind.Exit, p.Name, p.UnitId, match.Unit, null, localId: r.LocalId);
        }
        else if (r.Type == GateMatchType.Vehicle)
        {
            var v = await repo.GetVehicleAsync(r.Id, ct);
            if (v is null || v.ComplexId != ctx.ComplexId) return Result.Failure<GateEventDto>(GateErrors.NotFound);
            var match = await ctx.VehicleAsync(v, v.AuthorizedPlate ?? v.Plate, ct);
            if (r.Entry && (!match.CanEnter || match.Inside)) return Result.Failure<GateEventDto>(GateErrors.CannotEnter);
            if (!r.Entry && !match.Inside) return Result.Failure<GateEventDto>(GateErrors.NotFound);
            var pending = match.Note is not null;
            e = Event(ctx, r.Entry ? GateEventKind.Resident : GateEventKind.Exit, match.Name, v.UnitId, match.Unit,
                r.Entry && pending ? "Vehículo sin aprobar. Se avisó a la administración" : null, vehicleId: v.Id, localId: r.LocalId);
            if (r.Entry && pending) log.LogInformation("Aviso a la administración: vehículo sin aprobar {Plate} entró a {Unit}", match.Name, match.Unit);
        }
        else
        {
            var v = await repo.GetVisitAsync(r.Id, ct);
            if (v is null || v.ComplexId != ctx.ComplexId) return Result.Failure<GateEventDto>(GateErrors.NotFound);
            var match = await ctx.VisitAsync(v, ct);
            if (r.Entry)
            {
                if (!match.CanEnter || match.Inside) return Result.Failure<GateEventDto>(GateErrors.CannotEnter);
                v.EnteredAt = ctx.Now;
                v.ExitedAt = null;
                // A pie (sin cupo) o con la placa de la unidad: no ocupa cupo de visitantes.
                v.UsesVisitorParking = v.Plate is not null && match.Outcome == GateOutcome.Authorized && match.Note is null;
                log.LogInformation("Aviso al residente: llegó {Visitor} a {Unit}", v.VisitorName, match.Unit);
            }
            else
            {
                if (!v.IsInside) return Result.Failure<GateEventDto>(GateErrors.NotFound);
                v.ExitedAt = ctx.Now;
                v.UsesVisitorParking = false;
            }
            v.UpdatedAt = ctx.Now;
            e = Event(ctx, r.Entry ? GateEventKind.Entry : GateEventKind.Exit, $"{v.VisitorName} | {(v.AuthorizedByCall ? "Llamada" : "QR")}", v.UnitId, match.Unit,
                r.Entry && v.EndsAt is { } end ? $"Visita hasta las {GateText.Hour(end)}" : null, visitId: v.Id, localId: r.LocalId);
        }
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        // La visita ya no está «por llegar» en las otras pantallas de portería.
        if (r.Type == GateMatchType.Visit) await alerts.ChangedAsync(ctx.ComplexId, ct);
        return Result.Success(e.ToDto());
    }

    internal static GateEvent Event(GateContext ctx, GateEventKind kind, string who, Guid? unitId, string unit, string? note, Guid? visitId = null, Guid? vehicleId = null, Guid? correctsId = null, Guid? localId = null) =>
        new() { LocalId = localId, CorrectsId = correctsId, ComplexId = ctx.ComplexId, Kind = kind, Who = who, UnitId = unitId, UnitLabel = unit, Note = note, VisitId = visitId, VehicleId = vehicleId, GuardUserId = ctx.GuardId, At = ctx.Now };
}

/// <summary>CU-1.05.07: la unidad no autorizó o no contestó, o el resultado fue «No autorizado». Queda en la bitácora.</summary>
public sealed record DenyGateEntryCommand(string? Name, Guid? UnitId, string? Note, Guid? LocalId = null) : IRequest<Result<GateEventDto>>;

public sealed class DenyGateEntryHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<DenyGateEntryCommand, Result<GateEventDto>>
{
    public async Task<Result<GateEventDto>> Handle(DenyGateEntryCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateEventDto>(error);
        var unit = r.UnitId is { } id ? await ctx.UnitAsync(id, ct) : null;
        var who = string.IsNullOrWhiteSpace(r.Name) ? "Visitante sin registro" : r.Name.Trim();
        var note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim();
        var e = RegisterGateMoveHandler.Event(ctx, GateEventKind.Denied, who[..Math.Min(who.Length, 120)], unit?.Id, unit?.Label ?? "", note?[..Math.Min(note.Length, 200)], localId: r.LocalId);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(e.ToDto());
    }
}

/// <summary>
/// F9a y CU-1.09.06: con «Bloquear visitantes por mora», las urgencias (salud, policía, bomberos u otra) entran siempre.
/// Queda en la bitácora a nombre del vigilante, con el motivo, y se avisa a la administración.
/// </summary>
public sealed record EmergencyGateEntryCommand(Guid? UnitId, string? Name, string? Reason, Guid? LocalId = null) : IRequest<Result<GateEventDto>>;

public sealed class EmergencyGateEntryValidator : AbstractValidator<EmergencyGateEntryCommand>
{
    public static readonly string[] Reasons = ["Salud", "Policía", "Bomberos", "Otra urgencia"];

    public EmergencyGateEntryValidator()
    {
        RuleFor(x => x.UnitId).NotNull().WithMessage("Elige la unidad");
        RuleFor(x => x.Reason).Must(r => r is not null && Reasons.Contains(r)).WithMessage("Elige el motivo");
        RuleFor(x => x.Name).MaximumLength(80);
    }
}

public sealed class EmergencyGateEntryHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts, ILogger<EmergencyGateEntryHandler> log)
    : IRequestHandler<EmergencyGateEntryCommand, Result<GateEventDto>>
{
    public async Task<Result<GateEventDto>> Handle(EmergencyGateEntryCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateEventDto>(error);
        var unit = await ctx.UnitAsync(r.UnitId!.Value, ct);
        if (unit is null) return Result.Failure<GateEventDto>(GateErrors.NotFound);
        var who = string.IsNullOrWhiteSpace(r.Name) ? "Visitante" : r.Name.Trim();
        var e = RegisterGateMoveHandler.Event(ctx, GateEventKind.Emergency, $"{who} | {r.Reason}", unit.Id, unit.Label, "Se avisó a la administración", localId: r.LocalId);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        // Dato pendiente: aviso a la administración por la app y por correo.
        log.LogInformation("Entrada por urgencia ({Reason}) a {Unit}: aviso a la administración", r.Reason, unit.Label);
        await alerts.ChangedAsync(ctx.ComplexId, ct);
        return Result.Success(e.ToDto());
    }
}

/// <summary>
/// CU-1.05.08: registro rápido de la visita que el residente autorizó por teléfono. Queda adentro desde ahora,
/// «Autorizada por llamada». Sin cupo y con vehículo, entra a pie.
/// </summary>
public sealed record QuickGateVisitCommand(Guid? UnitId, string? VisitorName, string? Plate, int? DurationHours, Guid? LocalId = null) : IRequest<Result<GateEventDto>>;

public sealed class QuickGateVisitValidator : AbstractValidator<QuickGateVisitCommand>
{
    public QuickGateVisitValidator()
    {
        RuleFor(x => x.UnitId).NotNull().WithMessage("Elige la unidad");
        RuleFor(x => x.VisitorName).NotEmpty().WithMessage("Escribe el nombre del visitante").MaximumLength(80);
        RuleFor(x => x.Plate).MaximumLength(10);
        RuleFor(x => x.DurationHours).Must(h => h is { } v && VisitorDefaults.Durations.Contains(v)).WithMessage($"Máximo {VisitorDefaults.MaxHours} horas");
    }
}

public sealed class QuickGateVisitHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<QuickGateVisitCommand, Result<GateEventDto>>
{
    public async Task<Result<GateEventDto>> Handle(QuickGateVisitCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateEventDto>(error);
        var unit = await ctx.UnitAsync(r.UnitId!.Value, ct);
        if (unit is null) return Result.Failure<GateEventDto>(GateErrors.NotFound);
        // CU-1.09.06: con los visitantes bloqueados por mora no se registra la llamada; solo urgencias.
        if ((await ctx.ArrearsAsync(unit.Id, ct)).BlocksVisitors) return Result.Failure<GateEventDto>(GateErrors.VisitorsBlocked);
        if (r.DurationHours > (await ctx.RulesAsync(ct)).VisitMaxHours) throw new Rexi.Application.Common.Exceptions.ValidationException(
            new Dictionary<string, string[]> { ["durationHours"] = [$"Máximo {(await ctx.RulesAsync(ct)).VisitMaxHours} horas"] });
        var plate = GateText.Clean(r.Plate) is { Length: > 0 } p ? p : null;
        var ownCar = plate is not null && await repo.IsUnitVehicleAsync(unit.Id, plate, ct);
        var onFoot = plate is not null && !ownCar && await ctx.FreeSpotsAsync(ct) <= 0;
        var visit = await QuickVisits.NewAsync(repo, ctx.ComplexId, unit.Id, r.VisitorName!.Trim(), onFoot ? null : plate, plate is not null && !ownCar && !onFoot,
            ctx.Now, r.DurationHours!.Value, ctx.GuardId, ct);
        repo.Add(visit);
        var e = RegisterGateMoveHandler.Event(ctx, GateEventKind.Entry, $"{visit.VisitorName} | Llamada", unit.Id, unit.Label,
            onFoot ? "Autorizada por llamada. Entró a pie, sin cupo" : "Autorizada por llamada", visitId: visit.Id, localId: r.LocalId);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(e.ToDto());
    }
}

/// <summary>La visita que el residente autorizó por teléfono: la crea el registro rápido, con conexión o al sincronizar.</summary>
internal static class QuickVisits
{
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static async Task<Visit> NewAsync(IGateRepository repo, Guid complexId, Guid unitId, string name, string? plate, bool usesParking, DateTimeOffset at, int hours, Guid guardId, CancellationToken ct) => new()
    {
        ComplexId = complexId,
        UnitId = unitId,
        // La visita es de la unidad; si aún no tiene residentes, queda a nombre del vigilante (*Supuesto*).
        ResidentUserId = await repo.FirstResidentAsync(unitId, ct) ?? guardId,
        Kind = VisitKind.OneTime,
        VisitorName = name,
        Plate = plate,
        ShortCode = await NewCodeAsync(repo, ct),
        QrToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(),
        StartsAt = at,
        EndsAt = at.AddHours(hours),
        EnteredAt = at,
        UsesVisitorParking = usesParking,
        AuthorizedByCall = true,
        CreatedAt = at,
        UpdatedAt = at,
        CreatedBy = guardId,
    };

    private static async Task<string> NewCodeAsync(IGateRepository repo, CancellationToken ct)
    {
        for (;;)
        {
            var code = string.Concat(Enumerable.Range(0, 6).Select(_ => Letters[RandomNumberGenerator.GetInt32(Letters.Length)]));
            if (!await repo.ShortCodeExistsAsync(code, ct)) return code;
        }
    }
}

/// <summary>
/// CU-1.00.06: «Deshacer» del aviso de 10 s. Solo quien lo registró y dentro de 15 s (10 s del aviso más margen
/// de red, *Supuesto*). El registro queda marcado como deshecho y deja de contar; la visita vuelve a como estaba.
/// </summary>
public sealed record UndoGateEventCommand(Guid Id) : IRequest<Result>;

public sealed class UndoGateEventHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<UndoGateEventCommand, Result>
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(15);

    public async Task<Result> Handle(UndoGateEventCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure(error);
        var e = await repo.GetEventAsync(r.Id, ct);
        if (e is null || e.ComplexId != ctx.ComplexId || e.GuardUserId != ctx.GuardId) return Result.Failure(GateErrors.NotFound);
        // Una corrección no se deshace: se corrige el registro original con otra (como en el prototipo, su aviso no ofrece «Deshacer»).
        if (e.UndoneAt is not null || e.Kind == GateEventKind.Correction || ctx.Now - e.At > Window) return Result.Failure(GateErrors.CannotUndo);
        e.UndoneAt = ctx.Now;
        if (e.VisitId is { } visitId && await repo.GetVisitAsync(visitId, ct) is { } v)
        {
            if (v.AuthorizedByCall && e.Kind == GateEventKind.Entry && v.CreatedAt == e.At)
            {
                // Deshacer un registro rápido: la visita deja de valer.
                v.CancelledAt = ctx.Now;
                v.ExitedAt = ctx.Now;
                v.UsesVisitorParking = false;
            }
            else await GateMoves.RecomputeAsync(repo, v, e.Id, ct);
            v.UpdatedAt = ctx.Now;
        }
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

internal static class GateMoves
{
    /// <summary>
    /// Entrada y salida de la visita según los registros que siguen contando (sin el excluido, deshecho o anulado).
    /// `added`: uno que aún no se guarda y puede ser anterior a los que ya hay (llegó sin conexión).
    /// </summary>
    public static async Task RecomputeAsync(IGateRepository repo, Visit v, Guid excluded, CancellationToken ct, GateEvent? added = null)
    {
        var moves = (await repo.VisitMovesAsync(v.Id, ct)).Where(x => x.Id != excluded).Concat(added is null ? [] : [added]).OrderBy(x => x.At).ToList();
        var lastIn = moves.LastOrDefault(x => x.Kind == GateEventKind.Entry);
        var lastOut = moves.LastOrDefault(x => x.Kind == GateEventKind.Exit && (lastIn is null || x.At >= lastIn.At));
        var wasInside = v.IsInside;
        v.EnteredAt = lastIn?.At;
        v.ExitedAt = lastIn is null ? null : lastOut?.At;
        // Volver a estar adentro recupera el cupo; no estarlo lo libera.
        if (!v.IsInside) v.UsesVisitorParking = false;
        else if (!wasInside) v.UsesVisitorParking = v.Plate is not null && !await repo.IsUnitVehicleAsync(v.UnitId, v.Plate, ct);
    }
}
