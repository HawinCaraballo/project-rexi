using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;

namespace Rexi.API.Controllers;

/// <summary>Interés de mora y días de aviso del conjunto (openspec/changes/interes-de-mora; *Supuesto* hasta el concepto del abogado).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/late-interest")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class LateInterestController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<LateInterestDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LateInterestDto>> Get(Guid complexId, CancellationToken ct) => Reply(await sender.Send(new GetLateInterestQuery(complexId), ct));

    /// <summary>Rige desde hoy. 422 si la tasa supera la máxima legal; 409 si esa máxima no está definida.</summary>
    [HttpPut]
    [ProducesResponseType<LateInterestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<LateInterestDto>> Save(Guid complexId, SaveLateInterestRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new SaveLateInterestCommand(complexId, body.Kind, body.Value, body.ReminderDays), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary><c>Value</c>: porcentaje mensual o pesos por día, según <c>Kind</c>; se ignora con <c>off</c>.</summary>
public sealed record SaveLateInterestRequest(LateInterestKind? Kind, decimal? Value, int? ReminderDays);
