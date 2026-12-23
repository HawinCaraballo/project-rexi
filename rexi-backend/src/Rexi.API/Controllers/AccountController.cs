using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Finance;

namespace Rexi.API.Controllers;

/// <summary>C2 Mi cuenta (E02 › CU-1.02.06 y .07): saldo, cuotas enviadas y comprobantes de la unidad del residente.</summary>
[ApiController]
[Route("api/v1/me/account")]
[Authorize(Policy = Policies.Resident)]
public sealed class AccountController(ISender sender, IConfiguration config) : ControllerBase
{
    /// <summary>Peso máximo del comprobante: 10 MB (*Supuesto*).</summary>
    private const long MaxReceiptBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
    };

    [HttpGet]
    public async Task<ActionResult<AccountDto>> Get(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyAccountQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>CU-1.02.11: el propietario descarga su paz y salvo con saldo 0; el arrendatario recibe 403.</summary>
    [HttpGet("clearance")]
    public async Task<IActionResult> Clearance(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyClearancePdfQuery(), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    /// <summary>CU-1.02.06-08: PDF del recibo de una cuota enviada de la unidad, pagada o no; 404 si es de otra unidad o sigue en borrador.</summary>
    [HttpGet("fees/{feeId:guid}/receipt")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> FeeReceipt(Guid feeId, CancellationToken ct)
    {
        var result = await sender.Send(new GetMyFeeReceiptPdfQuery(feeId), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    /// <summary>
    /// CU-1.02.07: sube el comprobante (multipart: <c>file</c>, <c>amount</c>, <c>paidOn</c> yyyy-MM-dd y <c>feeId</c>,
    /// vacío para «Varias cuotas»). Devuelve la cuenta con el pago en validación.
    /// </summary>
    [HttpPost("receipts")]
    [RequestSizeLimit(MaxReceiptBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxReceiptBytes + 64 * 1024)]
    public async Task<ActionResult<AccountDto>> SubmitReceipt(
        IFormFile? file, [FromForm] decimal amount, [FromForm] DateOnly? paidOn, [FromForm] Guid? feeId, CancellationToken ct)
    {
        var ext = Path.GetExtension(file?.FileName ?? "");
        if (file is null || file.Length == 0 || !Allowed.ContainsKey(ext))
            return this.ToProblem(new Error(ErrorKind.Validation, "Elige la foto o el PDF del comprobante"));
        if (file.Length > MaxReceiptBytes)
            return this.ToProblem(new Error(ErrorKind.Validation, "El comprobante pesa más de 10 MB. Toma la foto de nuevo o sube un PDF más liviano."));

        await using var stream = file.OpenReadStream();
        var result = await sender.Send(new SubmitReceiptCommand(stream, ext.ToLowerInvariant(), file.FileName, Allowed[ext], amount, paidOn, feeId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <param name="Language">«en» vuelve a la interfaz en inglés; cualquier otro valor, a la de español.</param>
    public sealed record StartOnlinePaymentRequest(string? Language);

    /// <summary>
    /// Inicia un pago en línea por el saldo completo y devuelve en <c>checkoutUrl</c> la página del proveedor. 409 «Estás al día» sin saldo;
    /// 503 si el pago en línea está apagado o el proveedor no responde.
    /// </summary>
    [HttpPost("online-payments")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<OnlinePaymentDto>> StartOnlinePayment(StartOnlinePaymentRequest body, CancellationToken ct)
    {
        var site = (config["App:FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/');
        var result = await sender.Send(new StartOnlinePaymentCommand($"{site}{(body.Language == "en" ? "/en" : "")}/residente/mi-cuenta/pago"), ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetOnlinePayment), new { reference = result.Value!.Reference }, result.Value)
            : this.ToProblem(result.Error!);
    }

    /// <summary>Cómo va un pago en línea propio: pendiente, aprobado o fallido.</summary>
    [HttpGet("online-payments/{reference}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OnlinePaymentDto>> GetOnlinePayment(string reference, CancellationToken ct)
    {
        var result = await sender.Send(new GetOnlinePaymentQuery(reference), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
