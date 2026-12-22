using System.Globalization;
using System.Net;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Rexi.Application.Finance;
using Rexi.Infrastructure.Finance;

namespace Rexi.API.Controllers;

/// <summary>
/// Página de la pasarela de prueba: hace de proveedor para recorrer el pago completo en desarrollo. Sin <c>Payments:Provider=fake</c> responde 404,
/// y ese valor no arranca fuera de desarrollo.
/// </summary>
[ApiController]
[Route("api/v1/payments/gateway/fake/checkout")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class FakeCheckoutController(ISender sender, IServiceProvider services) : ControllerBase
{
    private readonly FakePaymentGateway? _gateway = services.GetService<FakePaymentGateway>();

    [HttpGet]
    public IActionResult Page([FromQuery] string reference)
    {
        if (_gateway?.FindCheckout(reference) is not { } checkout) return NotFound();
        var amount = checkout.Amount.ToString("#,0", CultureInfo.GetCultureInfo("es-CO"));
        var html = $"""
            <!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Pasarela de prueba</title>
            <body style="font-family:system-ui;max-width:28rem;margin:3rem auto;padding:0 1rem">
            <h1>Pasarela de prueba</h1><p>No mueve dinero. Solo existe en desarrollo.</p>
            <p>Referencia {WebUtility.HtmlEncode(checkout.Reference)}<br>Valor $ {amount}</p>
            <form method="post"><input type="hidden" name="reference" value="{WebUtility.HtmlEncode(checkout.Reference)}">
            <button name="status" value="Approved">Aprobar</button> <button name="status" value="Rejected">Rechazar</button> <button name="status" value="Pending">No responder</button>
            </form></body></html>
            """;
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpPost]
    public async Task<IActionResult> Decide([FromForm] string reference, [FromForm] GatewayStatus status, CancellationToken ct)
    {
        if (_gateway?.FindCheckout(reference) is not { } checkout) return NotFound();
        var transaction = new GatewayTransaction(reference, status, checkout.Amount, $"prueba-{Guid.NewGuid():N}");
        _gateway.Resolve(transaction);
        if (status != GatewayStatus.Pending)
        {
            var (body, signature) = _gateway.Notify(transaction);
            await sender.Send(new ReceiveGatewayNotificationCommand(FakePaymentGateway.Name, body, signature), ct);
        }
        return Redirect(checkout.ReturnUrl);
    }
}
