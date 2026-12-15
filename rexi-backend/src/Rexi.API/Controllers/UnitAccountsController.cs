using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;

namespace Rexi.API.Controllers;

/// <summary>A5 Estado de cuenta (E02 › CU-1.02.09). Solo la administradora del conjunto o la plataforma; un conjunto ajeno responde 404.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/accounts")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class UnitAccountsController(ISender sender) : ControllerBase
{
    public sealed record RegisterPaymentRequest(decimal Amount, DateOnly? PaidOn, PaymentMethod? Method, string? Reference);

    /// <summary>Unidades para el selector, con el propietario si tiene uno vinculado.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UnitOptionDto>>> Units(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new ListAccountUnitsQuery(complexId), ct));

    [HttpGet("{unitId:guid}")]
    public async Task<ActionResult<UnitAccountDto>> Get(Guid complexId, Guid unitId, CancellationToken ct) =>
        Reply(await sender.Send(new GetUnitAccountQuery(complexId, unitId), ct));

    /// <summary>CU-1.02.09: pago recibido directamente. El abono parcial responde 409 mientras siga bloqueado.</summary>
    [HttpPost("{unitId:guid}/payments")]
    public async Task<ActionResult<RegisterPaymentResultDto>> Register(Guid complexId, Guid unitId, RegisterPaymentRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new RegisterPaymentCommand(complexId, unitId, body.Amount, body.PaidOn, body.Method, body.Reference), ct));

    public sealed record VoidRequest(string? Reason);

    /// <summary>CU-1.02.10: anula un pago aplicado con motivo; queda en el historial.</summary>
    [HttpPost("{unitId:guid}/payments/{paymentId:guid}/void")]
    public async Task<ActionResult<VoidPaymentResultDto>> Void(Guid complexId, Guid unitId, Guid paymentId, VoidRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new VoidPaymentCommand(complexId, unitId, paymentId, body.Reason), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
