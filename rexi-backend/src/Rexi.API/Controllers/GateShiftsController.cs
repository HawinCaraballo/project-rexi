using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Gate;

namespace Rexi.API.Controllers;

/// <summary>Turnos de portería (E09 › CU-1.09.10): recibir, cerrar y consultarlos desde la administración.</summary>
[ApiController]
public sealed class GateShiftsController(ISender sender) : ControllerBase
{
    /// <summary>El turno abierto de quien ingresó, quién dejó el suyo abierto en este equipo y cómo queda la portería.</summary>
    [HttpGet("api/v1/gate/shift")]
    [Authorize(Policy = Policies.Gate)]
    public async Task<ActionResult<GateShiftStatusDto>> Current([FromQuery] string? device, CancellationToken ct) => Reply(await sender.Send(new GetGateShiftQuery(device), ct));

    public sealed record StartRequest(string? Device);

    /// <summary>Empieza el turno. Cierra el que otro vigilante dejó abierto en el mismo equipo.</summary>
    [HttpPost("api/v1/gate/shifts")]
    [Authorize(Policy = Policies.Gate)]
    public async Task<ActionResult<GateShiftDto>> Start(StartRequest body, CancellationToken ct) => Reply(await sender.Send(new StartGateShiftCommand(body.Device), ct));

    [HttpPost("api/v1/gate/shifts/{id:guid}/close")]
    [Authorize(Policy = Policies.Gate)]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new CloseGateShiftCommand(id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Turnos del conjunto, el más reciente primero.</summary>
    [HttpGet("api/v1/complexes/{complexId:guid}/gate-shifts")]
    [Authorize(Policy = Policies.ManageComplex)]
    public async Task<ActionResult<PagedResult<GateShiftListItemDto>>> List(Guid complexId, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Reply(await sender.Send(new ListGateShiftsQuery(complexId, page, pageSize), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
