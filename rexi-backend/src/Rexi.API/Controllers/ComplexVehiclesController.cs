using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Vehicles;

namespace Rexi.API.Controllers;

/// <summary>A4 Vehículos de la administradora (E03 › CU-1.03.06 a .09).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/vehicles")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexVehiclesController(ISender sender) : ControllerBase
{
    /// <summary>Lista por vista (<c>pending</c>, <c>alerts</c>, <c>approved</c>, <c>rejected</c>, <c>deactivated</c>), torre y «Registrado desde».</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<AdminVehicleDto>>> List(
        Guid complexId, [FromQuery] VehicleView view = VehicleView.Pending, [FromQuery] Guid? towerId = null, [FromQuery] DateOnly? since = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Reply(await sender.Send(new ListComplexVehiclesQuery(complexId, view, towerId, since, page, pageSize), ct));

    /// <summary>Contador «Vehículos por aprobar» del inicio.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<VehicleSummaryDto>> Summary(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new GetVehicleSummaryQuery(complexId), ct));

    [HttpGet("{vehicleId:guid}")]
    public async Task<ActionResult<AdminVehicleDetailDto>> Get(Guid complexId, Guid vehicleId, CancellationToken ct) =>
        Reply(await sender.Send(new GetComplexVehicleQuery(complexId, vehicleId), ct));

    /// <summary>Foto de la tarjeta de propiedad: solo la administradora.</summary>
    [HttpGet("{vehicleId:guid}/card")]
    public async Task<IActionResult> Card(Guid complexId, Guid vehicleId, CancellationToken ct)
    {
        var result = await sender.Send(new GetVehicleCardQuery(complexId, vehicleId), ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        var f = result.Value!;
        return File(f.Content, f.ContentType, f.FileName, enableRangeProcessing: false);
    }

    [HttpPost("{vehicleId:guid}/approve")]
    public Task<ActionResult<AdminVehicleDetailDto>> Approve(Guid complexId, Guid vehicleId, CancellationToken ct) => Decide(complexId, vehicleId, VehicleDecision.Approve, null, ct);

    public sealed record RejectRequest(string? Reason);

    [HttpPost("{vehicleId:guid}/reject")]
    public Task<ActionResult<AdminVehicleDetailDto>> Reject(Guid complexId, Guid vehicleId, RejectRequest body, CancellationToken ct) =>
        Decide(complexId, vehicleId, VehicleDecision.Reject, body.Reason, ct);

    /// <summary>Deshace la aprobación o el rechazo del último minuto (*Supuesto*).</summary>
    [HttpPost("{vehicleId:guid}/undo")]
    public Task<ActionResult<AdminVehicleDetailDto>> Undo(Guid complexId, Guid vehicleId, CancellationToken ct) => Decide(complexId, vehicleId, VehicleDecision.Undo, null, ct);

    [HttpPost("{vehicleId:guid}/deactivate")]
    public Task<ActionResult<AdminVehicleDetailDto>> Deactivate(Guid complexId, Guid vehicleId, CancellationToken ct) =>
        Decide(complexId, vehicleId, VehicleDecision.Deactivate, null, ct);

    public sealed record BatchRequest(IReadOnlyList<Guid>? Ids);

    /// <summary>Aprueba en lote solo los que no tienen alertas; responde por vehículo.</summary>
    [HttpPost("approve-batch")]
    public async Task<ActionResult<BatchApproveResultDto>> ApproveBatch(Guid complexId, BatchRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ApproveVehicleBatchCommand(complexId, body.Ids ?? []), ct));

    private async Task<ActionResult<AdminVehicleDetailDto>> Decide(Guid complexId, Guid vehicleId, VehicleDecision decision, string? reason, CancellationToken ct) =>
        Reply(await sender.Send(new ReviewVehicleCommand(complexId, vehicleId, decision, reason), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
