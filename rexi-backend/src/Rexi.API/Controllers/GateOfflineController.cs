using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Gate;

namespace Rexi.API.Controllers;

/// <summary>Portería sin conexión (E09 › CU-1.09.11 y .12): la lista que guarda la caseta, la subida de lo registrado y lo que chocó.</summary>
[ApiController]
public sealed class GateOfflineController(ISender sender) : ControllerBase
{
    /// <summary>Placas aprobadas, visitas autorizadas de las próximas 12 horas y unidades. Sin documentos, teléfonos ni mora.</summary>
    [HttpGet("api/v1/gate/offline-list")]
    [Authorize(Policy = Policies.Gate)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<OfflineListDto>> List(CancellationToken ct) => Reply(await sender.Send(new GetOfflineListQuery(), ct));

    public sealed record SyncRequest(DateTimeOffset SentAt, IReadOnlyList<OfflineEventDto>? Events);

    /// <summary>Sube hasta 100 registros hechos sin conexión. Repetir el envío no los duplica.</summary>
    [HttpPost("api/v1/gate/offline-events")]
    [Authorize(Policy = Policies.Gate)]
    public async Task<ActionResult<OfflineSyncDto>> Sync(SyncRequest body, CancellationToken ct) => Reply(await sender.Send(new SyncOfflineEventsCommand(body.SentAt, body.Events), ct));

    /// <summary>Registros que chocaron al sincronizar y siguen sin revisar.</summary>
    [HttpGet("api/v1/complexes/{complexId:guid}/gate-reviews")]
    [Authorize(Policy = Policies.ManageComplex)]
    public async Task<ActionResult<IReadOnlyList<GateReviewDto>>> Reviews(Guid complexId, CancellationToken ct) => Reply(await sender.Send(new ListGateReviewsQuery(complexId), ct));

    [HttpPost("api/v1/complexes/{complexId:guid}/gate-reviews/{id:guid}/reviewed")]
    [Authorize(Policy = Policies.ManageComplex)]
    public async Task<IActionResult> Reviewed(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new MarkGateReviewedCommand(complexId, id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
