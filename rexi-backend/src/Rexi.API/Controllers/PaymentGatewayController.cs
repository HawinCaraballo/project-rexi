using System.Text;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Rexi.API.Infrastructure;
using Rexi.Application.Finance;

namespace Rexi.API.Controllers;

/// <summary>
/// Webhook de la pasarela de pago. Es público porque lo llama el proveedor: la firma es lo que lo protege, junto con el límite de tasa.
/// </summary>
[ApiController]
[Route("api/v1/payments/gateway")]
public sealed class PaymentGatewayController(ISender sender) : ControllerBase
{
    public const string RateLimitPolicy = "gateway";
    public const string SignatureHeader = "X-Signature";
    private const int MaxBytes = 64 * 1024;

    /// <summary>Responde 200 también cuando la notificación es repetida; 401 si la firma no coincide.</summary>
    [HttpPost("{provider}")]
    [EnableRateLimiting(RateLimitPolicy)]
    [RequestSizeLimit(MaxBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Notify(string provider, CancellationToken ct)
    {
        // El cuerpo tal como llegó: la firma se calcula sobre esos bytes, no sobre un JSON vuelto a escribir.
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(ct);
        var result = await sender.Send(new ReceiveGatewayNotificationCommand(provider, body, Request.Headers[SignatureHeader].FirstOrDefault()), ct);
        return result.IsSuccess ? Ok() : this.ToProblem(result.Error!);
    }
}
