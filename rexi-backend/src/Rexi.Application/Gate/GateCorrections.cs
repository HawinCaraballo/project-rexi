using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Gate;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Gate;

public enum GateCorrectionKind
{
    /// <summary>«No pasó, se registró por error».</summary>
    Void,
    /// <summary>«La hora es otra».</summary>
    Time,
}

/// <summary>
/// CU-1.05.10: corregir una entrada o salida. El original no se borra: la corrección es un registro nuevo tipo «Corrección»
/// con el motivo. Si cambia quién está adentro, el cupo se recalcula.
/// </summary>
public sealed record CorrectGateEventCommand(Guid? EventId, GateCorrectionKind Kind, TimeOnly? Time, string? Reason) : IRequest<Result<GateEventDto>>;

public sealed class CorrectGateEventValidator : AbstractValidator<CorrectGateEventCommand>
{
    public CorrectGateEventValidator()
    {
        RuleFor(x => x.EventId).NotNull().WithMessage("Elige el registro");
        RuleFor(x => x.Time).NotNull().When(x => x.Kind == GateCorrectionKind.Time).WithMessage("Escribe la hora correcta");
        RuleFor(x => x.Reason).Must(r => (r ?? "").Trim().Length >= 6).WithMessage("Cuenta qué pasó").MaximumLength(300);
    }
}

public sealed class CorrectGateEventHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<CorrectGateEventCommand, Result<GateEventDto>>
{
    private static readonly Error NotCorrectable = new(ErrorKind.Conflict, "Ese registro ya no se puede corregir. Elige otro.");

    private static readonly Dictionary<GateEventKind, string> Names = new()
    {
        [GateEventKind.Entry] = "Entrada",
        [GateEventKind.Exit] = "Salida",
        [GateEventKind.Resident] = "Entrada de residente",
    };

    public async Task<Result<GateEventDto>> Handle(CorrectGateEventCommand r, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateEventDto>(error);
        var original = await repo.GetEventAsync(r.EventId!.Value, ct);
        if (original is null || original.ComplexId != ctx.ComplexId) return Result.Failure<GateEventDto>(GateErrors.NotFound);
        if (original.UndoneAt is not null || original.VoidedBy is not null || !Names.TryGetValue(original.Kind, out var name))
            return Result.Failure<GateEventDto>(NotCorrectable);

        var who = original.Who.Split(" | ")[0];
        var desc = r.Kind == GateCorrectionKind.Void
            ? $"{name} de {who} anulada"
            : $"Hora de {name.ToLowerInvariant()} de {who} cambiada a las {r.Time!.Value:HH\\:mm}";
        var correction = RegisterGateMoveHandler.Event(ctx, GateEventKind.Correction, original.Who, original.UnitId, original.UnitLabel,
            $"{desc}. Motivo: {r.Reason!.Trim()}", original.VisitId, original.VehicleId, original.Id);

        if (r.Kind == GateCorrectionKind.Void)
        {
            original.VoidedBy = correction.Id;
            if (original.VisitId is { } visitId && await repo.GetVisitAsync(visitId, ct) is { } v)
            {
                await GateMoves.RecomputeAsync(repo, v, original.Id, ct);
                v.UpdatedAt = ctx.Now;
            }
        }
        else if (original.VisitId is { } visitId && await repo.GetVisitAsync(visitId, ct) is { } v)
        {
            // La hora corregida es del día del registro, en Bogotá. Solo cambia la visita si era su entrada o salida vigente.
            var day = DateOnly.FromDateTime(Colombia.Local(original.At).DateTime);
            var at = Colombia.At(day, r.Time!.Value).ToUniversalTime();
            if (original.Kind == GateEventKind.Entry && v.EnteredAt == original.At) v.EnteredAt = at;
            if (original.Kind == GateEventKind.Exit && v.ExitedAt == original.At) v.ExitedAt = at;
            v.UpdatedAt = ctx.Now;
        }
        repo.Add(correction);
        await repo.SaveChangesAsync(ct);
        return Result.Success(correction.ToDto());
    }
}

/// <summary>B2 «En el conjunto»: visitas adentro, las vencidas primero. No se sancionan.</summary>
public sealed record GetGateInsideQuery : IRequest<Result<IReadOnlyList<GateInsideDto>>>;

public sealed class GetGateInsideHandler(IGateRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<GetGateInsideQuery, Result<IReadOnlyList<GateInsideDto>>>
{
    public async Task<Result<IReadOnlyList<GateInsideDto>>> Handle(GetGateInsideQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(repo, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<IReadOnlyList<GateInsideDto>>(error);
        var today = DateOnly.FromDateTime(Colombia.Local(ctx.Now).DateTime);
        var rows = new List<GateInsideDto>();
        foreach (var v in await repo.VisitsInsideAsync(ctx.ComplexId, ct))
        {
            var until = v.EndsAt ?? (v.To is { } to ? Colombia.At(today, to) : null);
            rows.Add(new GateInsideDto(v.Id, v.VisitorName, (await ctx.UnitAsync(v.UnitId, ct))?.Label ?? "", v.Plate, v.EnteredAt!.Value, until,
                VisitRules.StatusAt(v, ctx.Now) == VisitStatus.Expired, v.UsesVisitorParking));
        }
        return Result.Success<IReadOnlyList<GateInsideDto>>(rows.OrderByDescending(x => x.Expired).ToList());
    }
}
