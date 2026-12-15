using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Finance;

namespace Rexi.API.Controllers;

/// <summary>
/// A5 Generar cuotas (E02 › CU-1.02.01 a .04): requisitos, vista previa, generar el borrador y anularlo.
/// Solo la administradora del conjunto o la plataforma; un conjunto ajeno responde 404.
/// </summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/fees")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class FeesController(ISender sender) : ControllerBase
{
    public sealed record GenerateRequest(string Period, DateOnly? DueDate = null, IReadOnlyList<FeeAdjustment>? Adjustments = null);

    /// <summary>Cuotas del mes (borrador o enviadas).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FeeDto>>> List(Guid complexId, [FromQuery] string period, CancellationToken ct) =>
        Reply(await sender.Send(new ListFeesQuery(complexId, period), ct));

    /// <summary>CU-1.02.01: qué falta para generar. Cada motivo dice dónde se corrige.</summary>
    [HttpGet("requirements")]
    public async Task<ActionResult<FeeRequirementsDto>> Requirements(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new GetFeeRequirementsQuery(complexId), ct));

    /// <summary>CU-1.02.02: vista previa del mes (solo las unidades que faltan). 409 con los motivos si está bloqueado.</summary>
    [HttpGet("preview")]
    public async Task<ActionResult<FeePreviewDto>> Preview(Guid complexId, [FromQuery] string period, [FromQuery] DateOnly? dueDate, CancellationToken ct) =>
        Reply(await sender.Send(new GetFeePreviewQuery(complexId, period, dueDate), ct));

    /// <summary>CU-1.02.03 y .04: genera el borrador con los ajustes a mano. Repetirla no duplica.</summary>
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateFeesResultDto>> Generate(Guid complexId, GenerateRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new GenerateFeesCommand(complexId, body.Period, body.DueDate, body.Adjustments), ct));

    /// <summary>«Anular borrador» o «Revisar y regenerar»: las cuotas en borrador del mes quedan anuladas (no se borran).</summary>
    [HttpPost("{period}/void-draft")]
    public async Task<IActionResult> VoidDraft(Guid complexId, string period, CancellationToken ct)
    {
        var result = await sender.Send(new VoidFeeDraftCommand(complexId, period), ct);
        return result.IsSuccess ? Ok(new { voided = result.Value }) : this.ToProblem(result.Error!);
    }

    /// <summary>CU-1.02.05: envía los recibos del borrador en segundo plano. Idempotente: si ya va, devuelve el avance.</summary>
    [HttpPost("{period}/send")]
    public async Task<ActionResult<ReceiptDispatchDto>> Send(Guid complexId, string period, CancellationToken ct) =>
        Reply(await sender.Send(new SendReceiptsCommand(complexId, period), ct));

    /// <summary>Avance del envío: «n de total» y estado (enviando, terminado o cancelado).</summary>
    [HttpGet("{period}/dispatch")]
    public async Task<ActionResult<ReceiptDispatchDto>> Dispatch(Guid complexId, string period, CancellationToken ct) =>
        Reply(await sender.Send(new GetReceiptDispatchQuery(complexId, period), ct));

    /// <summary>«Cancelar envío»: detiene lo que falta; lo enviado no se devuelve.</summary>
    [HttpPost("{period}/dispatch/cancel")]
    public async Task<ActionResult<ReceiptDispatchDto>> CancelDispatch(Guid complexId, string period, CancellationToken ct) =>
        Reply(await sender.Send(new CancelReceiptDispatchCommand(complexId, period), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
