using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Visitors;
using Rexi.Domain.Gate;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Gate;

/// <summary>Textos y decisiones de portería (F5, `Buscar.tsx` › `evaluar` del prototipo).</summary>
internal static class GateText
{
    /// <summary>Guion que no parte la línea: «A‑101» no se corta en el resultado.</summary>
    public static string Nb(string s)
    {
        var i = s.IndexOf('-');
        return i < 0 ? s : string.Concat(s.AsSpan(0, i), "‑", s.AsSpan(i + 1));
    }

    public static string Hour(DateTimeOffset t) => Colombia.Local(t).ToString("HH:mm");

    /// <summary>Texto de portería para las reglas de mora: nunca el monto.</summary>
    public const string ArrearsNote = "Comunicarse con la administración";

    /// <summary>Solo los dígitos: «CC 99.000.001» → «99000001».</summary>
    public static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

    /// <summary>Quita espacios, puntos y guiones; en mayúsculas.</summary>
    public static string Clean(string? q) => new string((q ?? "").Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray()).ToUpperInvariant();
}

internal sealed class GateContext(IGateRepository repo, ICurrentUser user, TimeProvider clock)
{
    public Guid ComplexId { get; private set; }
    public Guid GuardId => user.UserId ?? Guid.Empty;
    public DateTimeOffset Now { get; } = clock.GetUtcNow();
    private IReadOnlyList<GateUnitRow>? units;

    public Error? Load()
    {
        if (user.ComplexId is not { } id) return GateErrors.NoComplex;
        ComplexId = id;
        return null;
    }

    public async Task<IReadOnlyList<GateUnitRow>> UnitsAsync(CancellationToken ct) => units ??= await repo.UnitsAsync(ComplexId, ct);

    public async Task<GateUnitRow?> UnitAsync(Guid id, CancellationToken ct) => (await UnitsAsync(ct)).FirstOrDefault(u => u.Id == id);

    private Rexi.Application.Rules.RuleSet? rules;
    private readonly Dictionary<Guid, Rexi.Application.Rules.UnitArrears> arrears = [];

    public DateOnly Today => DateOnly.FromDateTime(Colombia.Local(Now).DateTime);

    public async Task<Rexi.Application.Rules.RuleSet> RulesAsync(CancellationToken ct) => rules ??= await repo.RulesAsync(ComplexId, ct);

    /// <summary>Reglas de mora de la unidad (CU-1.09.06). Portería nunca ve montos.</summary>
    public async Task<Rexi.Application.Rules.UnitArrears> ArrearsAsync(Guid unitId, CancellationToken ct)
    {
        if (arrears.TryGetValue(unitId, out var a)) return a;
        return arrears[unitId] = await repo.ArrearsAsync(ComplexId, unitId, Today, await RulesAsync(ct), ct);
    }

    public async Task<int> FreeSpotsAsync(CancellationToken ct) => (await RulesAsync(ct)).VisitorParking - (await repo.CountInsideAsync(ComplexId, ct)).Parked;

    public async Task<GateMatchDto> VehicleAsync(Vehicle v, string query, CancellationToken ct)
    {
        var unit = await UnitAsync(v.UnitId, ct);
        var label = unit?.Label ?? "";
        var inside = await repo.LastVehicleMoveAsync(v.Id, ct) == GateEventKind.Resident;
        // Se buscó la placa que portería sigue autorizando mientras se revisa el cambio de un aprobado.
        var plate = v.AuthorizedPlate == query ? query : v.Plate;
        var pending = v.Status == VehicleStatus.PendingApproval && v.AuthorizedPlate != query;
        var listLabel = $"{plate} | Vehículo de {label}{(pending ? ", por aprobar" : "")}";
        if (v.Status is VehicleStatus.Deactivated or VehicleStatus.Rejected)
            // Puede ser el mismo residente: nunca se le niega la entrada (regla A1), por eso «Dice ser residente».
            return new(GateMatchType.Vehicle, v.Id, v.UnitId, label, plate, listLabel, GateOutcome.Denied,
                $"{plate} | Unidad {GateText.Nb(label)}",
                v.Status == VehicleStatus.Deactivated ? "Vehículo dado de baja" : "Vehículo rechazado por la administración",
                inside, CanEnter: false, CanCall: true, ClaimsResident: true);
        var spot = unit?.ParkingSlots.FirstOrDefault() is { } p ? $"Parqueadero {GateText.Nb(p)}" : "Sin parqueadero asignado";
        // Por aprobar: entra como residente y se avisa a la administradora (F5, regla A1).
        return new(GateMatchType.Vehicle, v.Id, v.UnitId, label, plate, listLabel, GateOutcome.Authorized,
            $"Vehículo residente | {plate} | Unidad {GateText.Nb(label)} | {spot}",
            pending ? "Vehículo sin aprobar. Entra como residente; se avisó a la administración."
                : (await ArrearsAsync(v.UnitId, ct)).NoteAtGate ? GateText.ArrearsNote : null,
            inside, CanEnter: true, CanCall: false, ClaimsResident: false);
    }

    /// <summary>
    /// CU-1.05.03: al residente nunca se le niega la entrada. *Supuesto:* portería no sigue si la persona está adentro, así que
    /// solo se registra la entrada.
    /// </summary>
    public async Task<GateMatchDto> PersonAsync(GatePersonRow p, CancellationToken ct)
    {
        var label = (await UnitAsync(p.UnitId, ct))?.Label ?? "";
        // «Mostrar nota de mora en portería» (CU-1.09.06): nunca el monto.
        var note = (await ArrearsAsync(p.UnitId, ct)).NoteAtGate ? GateText.ArrearsNote : null;
        return new(GateMatchType.Resident, p.Id, p.UnitId, label, p.Name, $"{p.Name} | {label}", GateOutcome.Authorized,
            $"{p.Role} | {p.Name} | Unidad {GateText.Nb(label)}", note, false, CanEnter: true, CanCall: false, ClaimsResident: false);
    }

    public async Task<GateMatchDto> VisitAsync(Visit v, CancellationToken ct)
    {
        if (v.ComplexId != ComplexId)
            return new(GateMatchType.Visit, v.Id, null, "", v.VisitorName, v.VisitorName, GateOutcome.Denied, v.VisitorName, "QR de otro conjunto",
                false, CanEnter: false, CanCall: false, ClaimsResident: false);
        var label = (await UnitAsync(v.UnitId, ct))?.Label ?? "";
        var unit = GateText.Nb(label);
        var listLabel = $"{v.VisitorName} | Visita a {label}";
        var status = VisitRules.StatusAt(v, Now);
        GateMatchDto Make(GateOutcome o, string detail, string? note, bool canEnter, bool canCall = false) =>
            new(GateMatchType.Visit, v.Id, v.UnitId, label, v.VisitorName, listLabel, o, detail, note, v.IsInside, canEnter, canCall, false);

        // CU-1.05.09 y CU-1.09.06: «Bloquear visitantes por mora» niega las entradas nuevas; la visita adentro sigue y
        // las urgencias entran siempre, con motivo.
        if (!v.IsInside && status == VisitStatus.Valid && (await ArrearsAsync(v.UnitId, ct)).BlocksVisitors)
            return new(GateMatchType.Visit, v.Id, v.UnitId, label, v.VisitorName, listLabel, GateOutcome.Denied,
                $"{v.VisitorName} | Visita a {unit}", GateText.ArrearsNote, false, CanEnter: false, CanCall: false, ClaimsResident: false, Emergency: true);
        if (status != VisitStatus.Valid && !(status == VisitStatus.Expired && v.IsInside))
        {
            var why = status switch
            {
                VisitStatus.Expired => v.EndsAt is { } end ? $"QR vencido: venció a las {GateText.Hour(end)}" : "QR vencido",
                VisitStatus.NotYetValid => $"Aún no vigente: empieza a las {GateText.Hour(v.StartsAt)}",
                VisitStatus.OutsideHours => $"Fuera de horario: {v.From:HH\\:mm}–{v.To:HH\\:mm}",
                _ => "El residente canceló la visita",
            };
            return Make(GateOutcome.Denied, $"{v.VisitorName} | Visita a {unit}", why, canEnter: false, canCall: true);
        }
        if (v.IsInside)
            return Make(GateOutcome.Authorized, $"{v.VisitorName} | Visita a {unit}",
                $"Ya registró entrada a las {GateText.Hour(v.EnteredAt!.Value)}{(status == VisitStatus.Expired ? ". Visita vencida" : "")}", true);
        if (v.Plate is { } plate && await repo.IsUnitVehicleAsync(v.UnitId, plate, ct))
            // Supuesto del prototipo: usa el parqueadero de la unidad y no ocupa un cupo de visitantes.
            return Make(GateOutcome.Authorized, $"{v.VisitorName} | Visita a {unit} | {plate}",
                $"{plate} es un vehículo de {unit}. Usa el parqueadero de la unidad, no un cupo de visitantes.", true);
        if (v.Plate is not null && await FreeSpotsAsync(ct) <= 0)
            return Make(GateOutcome.OnFoot, $"{v.VisitorName} | Visita a {unit}", $"Sin cupo de visitantes para {v.Plate}. Entra a pie; se avisó al residente.", true);
        var until = v.EndsAt is { } e ? $" | Hasta las {GateText.Hour(e)}" : v.To is { } to ? $" | Hasta las {to:HH\\:mm}" : "";
        return Make(GateOutcome.Authorized, $"{v.VisitorName} | Visita a {unit}{(v.Plate is null ? "" : $" | {v.Plate}")}{until}", null, true);
    }
}

/// <summary>CU-1.05.01, .02, .04 y .06: un solo campo para placa, código del QR o unidad.</summary>
public sealed record GateSearchQuery(string? Q) : IRequest<Result<GateSearchDto>>;

public sealed class GateSearchHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GateSearchQuery, Result<GateSearchDto>>
{
    public async Task<Result<GateSearchDto>> Handle(GateSearchQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateSearchDto>(error);
        var q = GateText.Clean(request.Q);
        GateSearchDto None(IReadOnlyList<string>? s = null) => new(GateSearchKind.None, q, [], null, s ?? []);
        if (q.Length == 0) return Result.Success(None());

        var code = await repo.VisitByCodeAsync(q, ct);
        if (code is not null) return Result.Success(new GateSearchDto(GateSearchKind.Match, q, [await ctx.VisitAsync(code, ct)], null, []));

        // «A-101» o «A101»: la etiqueta sin guion.
        var unit = (await ctx.UnitsAsync(ct)).FirstOrDefault(u => GateText.Clean(u.Label) == q);
        if (unit is not null) return Result.Success(new GateSearchDto(GateSearchKind.Unit, q, [], unit.Id, []));

        var matches = new List<GateMatchDto>();
        // CU-1.05.03: documento completo (6 dígitos o más) de un residente o de su núcleo familiar.
        var digits = GateText.Digits(q);
        if (digits.Length >= 6)
            foreach (var p in (await repo.PeopleAsync(ctx.ComplexId, null, ct)).Where(p => GateText.Digits(p.Document) == digits))
                matches.Add(await ctx.PersonAsync(p, ct));

        var vehicles = await repo.VehiclesByPlateAsync(ctx.ComplexId, q, ct);
        var visits = await repo.VisitsByPlateAsync(ctx.ComplexId, q, ct);
        foreach (var v in vehicles) matches.Add(await ctx.VehicleAsync(v, q, ct));
        foreach (var v in visits) matches.Add(await ctx.VisitAsync(v, ct));
        if (matches.Count == 1) return Result.Success(new GateSearchDto(GateSearchKind.Match, q, matches, null, []));
        // Visita y vehículo de la misma unidad con la misma placa: manda la visita, que ya trae la nota.
        if (matches.Count > 1 && visits.Count == 1 && matches.All(m => m.UnitId == visits[0].UnitId))
            return Result.Success(new GateSearchDto(GateSearchKind.Match, q, matches.Where(m => m.Type == GateMatchType.Visit).ToList(), null, []));
        if (matches.Count > 1) return Result.Success(new GateSearchDto(GateSearchKind.Many, q, matches, null, []));

        // «¿Quisiste decir…?»: hasta 3 placas conocidas que difieren en un solo carácter.
        var similar = (await repo.KnownPlatesAsync(ctx.ComplexId, ct))
            .Distinct()
            .Where(p => p.Length == q.Length && p != q && p.Zip(q).Count(x => x.First != x.Second) == 1)
            .Take(3)
            .ToList();
        return Result.Success(None(similar));
    }
}

/// <summary>El resultado de un vehículo o una visita, para elegir entre varias o abrir una esperada hoy.</summary>
public sealed record GetGateMatchQuery(GateMatchType Type, Guid Id) : IRequest<Result<GateMatchDto>>;

public sealed class GetGateMatchHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateMatchQuery, Result<GateMatchDto>>
{
    public async Task<Result<GateMatchDto>> Handle(GetGateMatchQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateMatchDto>(error);
        if (request.Type == GateMatchType.Resident)
        {
            var p = (await repo.PeopleAsync(ctx.ComplexId, null, ct)).FirstOrDefault(x => x.Id == request.Id);
            return p is null ? Result.Failure<GateMatchDto>(GateErrors.NotFound) : Result.Success(await ctx.PersonAsync(p, ct));
        }
        if (request.Type == GateMatchType.Vehicle)
        {
            var v = await repo.GetVehicleAsync(request.Id, ct);
            return v is null || v.ComplexId != ctx.ComplexId ? Result.Failure<GateMatchDto>(GateErrors.NotFound) : Result.Success(await ctx.VehicleAsync(v, v.Plate, ct));
        }
        var visit = await repo.GetVisitAsync(request.Id, ct);
        return visit is null || visit.ComplexId != ctx.ComplexId ? Result.Failure<GateMatchDto>(GateErrors.NotFound) : Result.Success(await ctx.VisitAsync(visit, ct));
    }
}

/// <summary>Unidades del conjunto para «¿A qué unidad va?».</summary>
public sealed record GetGateUnitsQuery : IRequest<Result<IReadOnlyList<GateUnitOptionDto>>>;

public sealed class GetGateUnitsHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateUnitsQuery, Result<IReadOnlyList<GateUnitOptionDto>>>
{
    public async Task<Result<IReadOnlyList<GateUnitOptionDto>>> Handle(GetGateUnitsQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<IReadOnlyList<GateUnitOptionDto>>(error);
        return Result.Success<IReadOnlyList<GateUnitOptionDto>>((await ctx.UnitsAsync(ct)).Select(u => new GateUnitOptionDto(u.Id, u.Label)).ToList());
    }
}

/// <summary>CU-1.05.07: teléfonos de la unidad y visitas esperadas hoy que aún no entran (M03). Nunca montos.</summary>
public sealed record GetGateUnitQuery(Guid UnitId) : IRequest<Result<GateUnitDto>>;

public sealed class GetGateUnitHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateUnitQuery, Result<GateUnitDto>>
{
    public async Task<Result<GateUnitDto>> Handle(GetGateUnitQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateUnitDto>(error);
        var unit = await ctx.UnitAsync(request.UnitId, ct);
        if (unit is null) return Result.Failure<GateUnitDto>(GateErrors.NotFound);
        var residents = (await repo.ResidentsOfUnitAsync(unit.Id, ct))
            .Select(r => new GateResidentDto(r.Name, r.Relation == Rexi.Domain.Residential.ResidentRelation.Owner ? "Propietario" : "Arrendatario", r.Phone))
            .ToList();
        var today = DateOnly.FromDateTime(Colombia.Local(ctx.Now).DateTime);
        var expected = (await repo.VisitsOfUnitAsync(unit.Id, ct))
            .Where(v => v.EnteredAt is null && VisitRules.StatusAt(v, ctx.Now) is VisitStatus.Valid or VisitStatus.NotYetValid)
            .Where(v => v.Kind == VisitKind.Frequent || DateOnly.FromDateTime(Colombia.Local(v.StartsAt).DateTime) == today)
            .Select(v => new GateExpectedDto(v.Id, v.VisitorName, v.Kind == VisitKind.Frequent ? $"{v.From:HH\\:mm} a {v.To:HH\\:mm}" : $"Desde las {GateText.Hour(v.StartsAt)}"))
            .ToList();
        return Result.Success(new GateUnitDto(unit.Id, unit.Label, residents, expected, (await ctx.ArrearsAsync(unit.Id, ct)).BlocksVisitors));
    }
}

/// <summary>Resumen del turno: visitantes adentro y cupos (las encomiendas llegan con E07).</summary>
public sealed record GetGateSummaryQuery : IRequest<Result<GateSummaryDto>>;

public sealed class GetGateSummaryHandler(IGateRepository repo, Rexi.Application.Parcels.IParcelRepository parcels, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateSummaryQuery, Result<GateSummaryDto>>
{
    public async Task<Result<GateSummaryDto>> Handle(GetGateSummaryQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateSummaryDto>(error);
        var (inside, parked) = await repo.CountInsideAsync(ctx.ComplexId, ct);
        return Result.Success(new GateSummaryDto(inside, parked, (await ctx.RulesAsync(ct)).VisitorParking, await parcels.CountPendingAsync(ctx.ComplexId, ct)));
    }
}

/// <summary>CU-1.05.11: la bitácora de hoy (hora de Bogotá) o, con <c>Shift</c>, desde que quien pregunta recibió su turno. Lo más reciente primero.</summary>
public sealed record GetGateLogQuery(bool Shift = false) : IRequest<Result<IReadOnlyList<GateEventDto>>>;

public sealed class GetGateLogHandler(IGateRepository repo, IGateShiftRepository shifts, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateLogQuery, Result<IReadOnlyList<GateEventDto>>>
{
    public async Task<Result<IReadOnlyList<GateEventDto>>> Handle(GetGateLogQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<IReadOnlyList<GateEventDto>>(error);
        var today = DateOnly.FromDateTime(Colombia.Local(ctx.Now).DateTime);
        var from = Colombia.At(today, TimeOnly.MinValue);
        var to = from.AddDays(1);
        // Un turno de noche pasa la medianoche. Sin turno abierto, el día.
        if (request.Shift && await shifts.UnclosedOfAsync(ctx.GuardId, ct) is { } shift && shift.IsOpenAt(ctx.Now)) (from, to) = (shift.OpenedAt, shift.Limit);
        var events = await repo.EventsAsync(ctx.ComplexId, from, to, ct);
        return Result.Success<IReadOnlyList<GateEventDto>>(events.Select(e => e.ToDto()).ToList());
    }
}

public static class GateEventMapping
{
    public static GateEventDto ToDto(this GateEvent e) => new(e.Id, e.Kind, e.Who, e.UnitLabel, e.Note, e.At, e.VoidedBy is not null, e.SyncedAt is not null, e.ReviewReason, e.ReviewedAt is not null);
}

/// <summary>CU-1.05.03 «Dice ser residente»: se elige la unidad y se compara el documento con los de la unidad.</summary>
public sealed record VerifyGateResidentCommand(Guid? UnitId, string? Document) : IRequest<Result<GateVerifyDto>>;

public sealed class VerifyGateResidentValidator : AbstractValidator<VerifyGateResidentCommand>
{
    public VerifyGateResidentValidator()
    {
        RuleFor(x => x.UnitId).NotNull().WithMessage("Elige la unidad");
        RuleFor(x => x.Document).Must(d => GateText.Digits(d).Length >= 6).WithMessage("Escribe el documento completo, solo números");
    }
}

public sealed class VerifyGateResidentHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<VerifyGateResidentCommand, Result<GateVerifyDto>>
{
    public async Task<Result<GateVerifyDto>> Handle(VerifyGateResidentCommand request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateVerifyDto>(error);
        if (await ctx.UnitAsync(request.UnitId!.Value, ct) is null) return Result.Failure<GateVerifyDto>(GateErrors.NotFound);
        var digits = GateText.Digits(request.Document);
        var p = (await repo.PeopleAsync(ctx.ComplexId, request.UnitId, ct)).FirstOrDefault(x => GateText.Digits(x.Document) == digits);
        return Result.Success(p is null ? new GateVerifyDto(false, null) : new GateVerifyDto(true, await ctx.PersonAsync(p, ct)));
    }
}
