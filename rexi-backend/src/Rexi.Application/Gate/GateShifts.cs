using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Parcels;
using Rexi.Application.Residential;
using Rexi.Domain.Gate;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Gate;

public sealed record GateShiftRow(GateShift Shift, string GuardName);

public interface IGateShiftRepository
{
    /// <summary>Turno sin cerrar del vigilante, aunque ya pasara el máximo de horas.</summary>
    Task<GateShift?> UnclosedOfAsync(Guid guardId, CancellationToken ct);
    /// <summary>Turno sin cerrar de otro vigilante en ese equipo.</summary>
    Task<GateShiftRow?> UnclosedOnDeviceAsync(Guid complexId, string deviceId, Guid exceptGuardId, CancellationToken ct);
    /// <summary>Cierra los sin cerrar del vigilante y del equipo, y abre el nuevo. Si a la vez se abrió otro del mismo vigilante, devuelve ese.</summary>
    Task<GateShift> StartAsync(GateShift shift, CancellationToken ct);
    Task<GateShift?> GetAsync(Guid id, CancellationToken ct);
    Task CloseAllOfAsync(Guid guardId, ShiftClosure closure, DateTimeOffset now, CancellationToken ct);
    Task<(IReadOnlyList<GateShiftRow> Rows, int Total)> ListAsync(Guid complexId, int page, int pageSize, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record GateShiftDto(Guid Id, DateTimeOffset OpenedAt);

/// <summary>Cómo queda la portería: lo que ve quien recibe y quien cierra.</summary>
public sealed record GateHandoverDto(int VisitorsInside, int VisitsOverdue, int ParcelsPending);

/// <summary><c>Current</c> es null si aún no recibe el turno. <c>PreviousGuard</c>: quién dejó el suyo abierto en este equipo.</summary>
public sealed record GateShiftStatusDto(GateShiftDto? Current, string? PreviousGuard, GateHandoverDto Handover);

public sealed record GateShiftListItemDto(Guid Id, string Guard, DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt, ShiftClosure? Closure);

/// <summary>El turno de quien ingresó y el resumen de la portería.</summary>
public sealed record GetGateShiftQuery(string? DeviceId) : IRequest<Result<GateShiftStatusDto>>;

public sealed class GetGateShiftHandler(IGateShiftRepository shifts, IGateRepository gate, IParcelRepository parcels, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetGateShiftQuery, Result<GateShiftStatusDto>>
{
    public async Task<Result<GateShiftStatusDto>> Handle(GetGateShiftQuery request, CancellationToken ct)
    {
        var ctx = new GateContext(gate, user, clock);
        if (ctx.Load() is { } error) return Result.Failure<GateShiftStatusDto>(error);
        var mine = await shifts.UnclosedOfAsync(ctx.GuardId, ct);
        var current = mine is not null && mine.IsOpenAt(ctx.Now) ? new GateShiftDto(mine.Id, mine.OpenedAt) : null;
        var previous = current is null && !string.IsNullOrWhiteSpace(request.DeviceId)
            ? await shifts.UnclosedOnDeviceAsync(ctx.ComplexId, request.DeviceId, ctx.GuardId, ct)
            : null;
        var inside = await gate.VisitsInsideAsync(ctx.ComplexId, ct);
        return Result.Success(new GateShiftStatusDto(
            current,
            previous is not null && previous.Shift.IsOpenAt(ctx.Now) ? previous.GuardName : null,
            new GateHandoverDto(inside.Count, inside.Count(v => VisitRules.StatusAt(v, ctx.Now) == VisitStatus.Expired), await parcels.CountPendingAsync(ctx.ComplexId, ct))));
    }
}

/// <summary>«Empezar turno». Si ya tenía uno abierto, sigue en ese.</summary>
public sealed record StartGateShiftCommand(string? DeviceId) : IRequest<Result<GateShiftDto>>;

public sealed class StartGateShiftValidator : AbstractValidator<StartGateShiftCommand>
{
    public StartGateShiftValidator() => RuleFor(x => x.DeviceId).NotEmpty().WithMessage("Falta el equipo").MaximumLength(64).WithMessage("El equipo no es válido");
}

public sealed class StartGateShiftHandler(IGateShiftRepository shifts, ICurrentUser user, TimeProvider clock, ILogger<StartGateShiftHandler> log)
    : IRequestHandler<StartGateShiftCommand, Result<GateShiftDto>>
{
    public async Task<Result<GateShiftDto>> Handle(StartGateShiftCommand request, CancellationToken ct)
    {
        if (user.ComplexId is not { } complexId || user.UserId is not { } guardId) return Result.Failure<GateShiftDto>(GateErrors.NoComplex);
        var now = clock.GetUtcNow();
        var shift = await shifts.UnclosedOfAsync(guardId, ct);
        if (shift is null || !shift.IsOpenAt(now))
        {
            shift = await shifts.StartAsync(new GateShift { ComplexId = complexId, GuardUserId = guardId, DeviceId = request.DeviceId!, OpenedAt = now }, ct);
            log.LogInformation("Turno {ShiftId} de {GuardId} en {ComplexId}", shift.Id, guardId, complexId);
        }
        return Result.Success(new GateShiftDto(shift.Id, shift.OpenedAt));
    }
}

/// <summary>«Cerrar turno»: solo el propio. Repetirlo no cambia nada.</summary>
public sealed record CloseGateShiftCommand(Guid Id) : IRequest<Result>;

public sealed class CloseGateShiftHandler(IGateShiftRepository shifts, ICurrentUser user, TimeProvider clock) : IRequestHandler<CloseGateShiftCommand, Result>
{
    public async Task<Result> Handle(CloseGateShiftCommand request, CancellationToken ct)
    {
        var shift = await shifts.GetAsync(request.Id, ct);
        if (shift is null || shift.GuardUserId != user.UserId || shift.ComplexId != user.ComplexId) return Result.Failure(GateErrors.NotFound);
        shift.Close(ShiftClosure.Guard, clock.GetUtcNow());
        await shifts.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>A8 Portería › Turnos: los del conjunto, el más reciente primero.</summary>
public sealed record ListGateShiftsQuery(Guid ComplexId, int Page, int PageSize) : IRequest<Result<PagedResult<GateShiftListItemDto>>>;

public sealed class ListGateShiftsHandler(IResidentialRepository repo, IGateShiftRepository shifts, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListGateShiftsQuery, Result<PagedResult<GateShiftListItemDto>>>
{
    public async Task<Result<PagedResult<GateShiftListItemDto>>> Handle(ListGateShiftsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<PagedResult<GateShiftListItemDto>>(loaded.Error!);
        var (page, size) = (Math.Max(1, request.Page), Math.Clamp(request.PageSize, 1, 100));
        var (rows, total) = await shifts.ListAsync(request.ComplexId, page, size, ct);
        var now = clock.GetUtcNow();
        return Result.Success(new PagedResult<GateShiftListItemDto>(rows.Select(r => Item(r, now)).ToList(), page, size, total));
    }

    private static GateShiftListItemDto Item(GateShiftRow r, DateTimeOffset now)
    {
        // Uno olvidado se ve cerrado en su límite aunque nadie haya vuelto a ingresar.
        var forgotten = r.Shift.ClosedAt is null && !r.Shift.IsOpenAt(now);
        return new GateShiftListItemDto(r.Shift.Id, r.GuardName, r.Shift.OpenedAt, forgotten ? r.Shift.Limit : r.Shift.ClosedAt, forgotten ? ShiftClosure.Expired : r.Shift.Closure);
    }
}
