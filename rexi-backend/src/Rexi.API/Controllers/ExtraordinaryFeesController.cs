using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;

namespace Rexi.API.Controllers;

/// <summary>
/// Cuotas extraordinarias de la administradora (*Supuesto*, openspec/changes/cuota-extraordinaria): definir, repartir entre
/// las unidades, editar y cancelar. Solo la administradora del conjunto o la plataforma; un conjunto ajeno responde 404.
/// </summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/extraordinary-fees")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ExtraordinaryFeesController(ISender sender) : ControllerBase
{
    /// <summary>Lo que se escribe al crear o editar. <c>Amount</c>: total por repartir (por coeficiente) o valor por unidad (fijo).</summary>
    public sealed record SaveRequest(string Name, string? Reason, string? ActReference, DateOnly ChargeDate, ExtraordinarySplit Split, decimal Amount)
    {
        public ExtraordinaryFeeInput ToInput() => new(Name, Reason, ActReference, ChargeDate, Split, Amount);
    }

    /// <summary>Valor y reparto por calcular; <c>Amount</c> como en <see cref="SaveRequest"/>.</summary>
    public sealed record PreviewRequest(ExtraordinarySplit Split, decimal Amount);

    public sealed record CancelRequest(string? Reason = null);

    /// <summary>Las extraordinarias del conjunto, la más reciente primero.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ExtraordinaryFeeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExtraordinaryFeeDto>>> List(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new ListExtraordinaryFeesQuery(complexId), ct));

    [HttpGet("{id:guid}", Name = "GetExtraordinaryFee")]
    [ProducesResponseType<ExtraordinaryFeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExtraordinaryFeeDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetExtraordinaryFeeQuery(complexId, id), ct));

    /// <summary>Cuánto pagaría cada unidad, sin guardar nada. 409 si aún no se puede repartir (sin unidades o sin coeficientes).</summary>
    [HttpPost("preview")]
    [ProducesResponseType<ExtraordinaryPreviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ExtraordinaryPreviewDto>> Preview(Guid complexId, PreviewRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new PreviewExtraordinaryFeeQuery(complexId, body.Split, body.Amount), ct));

    /// <summary>Crea la extraordinaria y reparte su valor entre las unidades. 409 si el mes ya tiene cuotas.</summary>
    [HttpPost]
    [ProducesResponseType<ExtraordinaryFeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ExtraordinaryFeeDto>> Create(Guid complexId, SaveRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new CreateExtraordinaryFeeCommand(complexId, body.ToInput()), ct);
        return result.IsSuccess
            ? CreatedAtRoute("GetExtraordinaryFee", new { complexId, id = result.Value!.Id }, result.Value)
            : this.ToProblem(result.Error!);
    }

    /// <summary>Edita una extraordinaria que aún no está en ninguna cuota y recalcula el reparto.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ExtraordinaryFeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExtraordinaryFeeDto>> Update(Guid complexId, Guid id, SaveRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new UpdateExtraordinaryFeeCommand(complexId, id, body.ToInput()), ct));

    /// <summary>Cancela la extraordinaria. Las cuotas en borrador se recalculan sin ella; 409 si ya se cobró.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<ExtraordinaryFeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExtraordinaryFeeDto>> Cancel(Guid complexId, Guid id, CancelRequest? body, CancellationToken ct) =>
        Reply(await sender.Send(new CancelExtraordinaryFeeCommand(complexId, id, body?.Reason), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
