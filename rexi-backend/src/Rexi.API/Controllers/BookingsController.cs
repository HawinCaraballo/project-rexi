using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Bookings;
using Rexi.Application.Common;

namespace Rexi.API.Controllers;

/// <summary>C5 Reservas del residente (E07 › CU-1.07.08 a .10).</summary>
[ApiController]
[Route("api/v1/me/bookings")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyBookingsController(ISender mediator) : ControllerBase
{
    /// <summary>Reservas de la unidad, de la más antigua a la más reciente.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> List([FromQuery] Guid? unitId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetMyBookingsQuery(unitId), ct));

    /// <summary>Zonas que se reservan y si la mora bloquea reservas nuevas.</summary>
    [HttpGet("zones")]
    public async Task<ActionResult<MyBookingZonesDto>> Zones([FromQuery] Guid? unitId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetMyBookingZonesQuery(unitId), ct));

    /// <summary>Los próximos 14 días con sus bloques (libre, ocupado, no disponible) y la regla que incumple cada día.</summary>
    [HttpGet("zones/{zoneId:guid}/availability")]
    public async Task<ActionResult<ZoneAvailabilityDto>> Availability(Guid zoneId, [FromQuery] Guid? unitId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetZoneAvailabilityQuery(zoneId, unitId), ct));

    public sealed record CreateRequest(Guid? UnitId, Guid? ZoneId, DateOnly? Date, int? Hour, int? People, string? Note);

    /// <summary>409 si otra unidad tomó el bloque o si la mora bloquea reservas; 422 con la regla incumplida.</summary>
    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create(CreateRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(new CreateBookingCommand(body.UnitId, body.ZoneId, body.Date, body.Hour, body.People, body.Note), ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new CancelMyBookingCommand(id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>A6 Zonas comunes de la administradora (E07 › CU-1.07.13 y .14).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/booking-zones")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexBookingZonesController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdminZonesDto>> List(Guid complexId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetAdminZonesQuery(complexId), ct));

    [HttpGet("{zoneId:guid}")]
    public async Task<ActionResult<ZoneDto>> Get(Guid complexId, Guid zoneId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetAdminZoneQuery(complexId, zoneId), ct));

    public sealed record ZoneRequest(
        string? Name, int? Capacity, int BlockHours, int NoticeDays, int CancelHours, int MaxPerMonth, bool RequiresApproval, IReadOnlyList<ZoneDayDto>? Schedule, decimal? CanonAmount = null);

    [HttpPost]
    public async Task<ActionResult<ZoneDto>> Create(Guid complexId, ZoneRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(Save(complexId, null, body), ct));

    [HttpPut("{zoneId:guid}")]
    public async Task<ActionResult<ZoneDto>> Update(Guid complexId, Guid zoneId, ZoneRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(Save(complexId, zoneId, body), ct));

    public sealed record ClosureRequest(DateOnly? From, DateOnly? To, string? Reason, bool Confirm);

    /// <summary>Con reservas en esas fechas y sin <c>confirm</c>, responde 409 <c>reservas-afectadas</c> con cuántas son.</summary>
    [HttpPost("{zoneId:guid}/closures")]
    public async Task<ActionResult<ClosureResultDto>> Close(Guid complexId, Guid zoneId, ClosureRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(new CloseZoneCommand(complexId, zoneId, body.From, body.To, body.Reason, body.Confirm), ct));

    [HttpDelete("closures/{closureId:guid}")]
    public Task<IActionResult> Remove(Guid complexId, Guid closureId, CancellationToken ct) => Closure(complexId, closureId, false, ct);

    /// <summary>Deshace «Quitar» en los 15 s siguientes.</summary>
    [HttpPost("closures/{closureId:guid}/restore")]
    public Task<IActionResult> Restore(Guid complexId, Guid closureId, CancellationToken ct) => Closure(complexId, closureId, true, ct);

    private async Task<IActionResult> Closure(Guid complexId, Guid closureId, bool restore, CancellationToken ct)
    {
        var result = await mediator.Send(new RemoveClosureCommand(complexId, closureId, restore), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private static SaveZoneCommand Save(Guid complexId, Guid? zoneId, ZoneRequest b) =>
        new(complexId, zoneId, b.Name, b.Capacity, b.BlockHours, b.NoticeDays, b.CancelHours, b.MaxPerMonth, b.RequiresApproval, b.Schedule, b.CanonAmount);

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

public sealed record BookingReasonRequest(string? Reason);

/// <summary>A6 Reservas de la administradora: por aprobar, calendario y decisiones (E07 › CU-1.07.11 y .12).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/bookings")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexBookingsController(ISender mediator) : ControllerBase
{
    [HttpGet("pending")]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> Pending(Guid complexId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetPendingBookingsQuery(complexId), ct));

    /// <summary>Reservas activas del mes (<c>month</c> como 2026-12), de todas las zonas o de una.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> Calendar(Guid complexId, [FromQuery] string? month, [FromQuery] Guid? zoneId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetBookingCalendarQuery(complexId, month, zoneId), ct));

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid complexId, Guid id, CancellationToken ct) =>
        Done(await mediator.Send(new ApproveBookingCommand(complexId, id), ct));

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid complexId, Guid id, BookingReasonRequest body, CancellationToken ct) =>
        Done(await mediator.Send(new RejectBookingCommand(complexId, id, body.Reason), ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid complexId, Guid id, BookingReasonRequest body, CancellationToken ct) =>
        Done(await mediator.Send(new CancelBookingByAdminCommand(complexId, id, body.Reason), ct));

    /// <summary>Deshace aprobar, rechazar o cancelar en los 15 s siguientes.</summary>
    [HttpPost("{id:guid}/undo")]
    public async Task<IActionResult> Undo(Guid complexId, Guid id, CancellationToken ct) =>
        Done(await mediator.Send(new UndoBookingDecisionCommand(complexId, id), ct));

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
