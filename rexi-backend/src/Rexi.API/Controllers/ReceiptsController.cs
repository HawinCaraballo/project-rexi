using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Finance;

namespace Rexi.API.Controllers;

/// <summary>
/// A5 Comprobantes por validar (E02 › CU-1.02.08). Solo la administradora del conjunto o la plataforma; un conjunto ajeno responde 404.
/// Las acciones devuelven la fila si sigue en la lista (en espera, deshecha) o 204 si salió (validada, rechazada).
/// </summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/receipts")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ReceiptsController(ISender sender) : ControllerBase
{
    public sealed record RejectRequest(string? Reason);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ValidatingReceiptDto>>> List(Guid complexId, CancellationToken ct)
    {
        var result = await sender.Send(new ListValidatingReceiptsQuery(complexId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>La foto o el PDF que subió el residente, para verlo en el diálogo.</summary>
    [HttpGet("{paymentId:guid}/file")]
    public async Task<IActionResult> File(Guid complexId, Guid paymentId, CancellationToken ct)
    {
        var result = await sender.Send(new GetReceiptFileQuery(complexId, paymentId), ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        var f = result.Value!;
        return File(f.Content, f.ContentType, f.FileName, enableRangeProcessing: false);
    }

    [HttpPost("{paymentId:guid}/validate")]
    public Task<IActionResult> Validate(Guid complexId, Guid paymentId, CancellationToken ct) =>
        Review(new ReviewReceiptCommand(complexId, paymentId, ReceiptDecision.Validate), ct);

    [HttpPost("{paymentId:guid}/reject")]
    public Task<IActionResult> Reject(Guid complexId, Guid paymentId, RejectRequest body, CancellationToken ct) =>
        Review(new ReviewReceiptCommand(complexId, paymentId, ReceiptDecision.Reject, body.Reason), ct);

    [HttpPost("{paymentId:guid}/hold")]
    public Task<IActionResult> Hold(Guid complexId, Guid paymentId, CancellationToken ct) =>
        Review(new ReviewReceiptCommand(complexId, paymentId, ReceiptDecision.HoldForBank), ct);

    [HttpPost("{paymentId:guid}/undo")]
    public Task<IActionResult> Undo(Guid complexId, Guid paymentId, CancellationToken ct) =>
        Review(new ReviewReceiptCommand(complexId, paymentId, ReceiptDecision.Undo), ct);

    private async Task<IActionResult> Review(ReviewReceiptCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        return result.Value is null ? NoContent() : Ok(result.Value);
    }
}
