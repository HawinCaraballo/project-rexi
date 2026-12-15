using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Rules;

namespace Rexi.API.Controllers;

/// <summary>A8 Reglas del conjunto (E09 › CU-1.09.01 a .05).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/rules")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class RulesController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ComplexRulesDto>> Get(Guid complexId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetComplexRulesQuery(complexId), ct));

    /// <summary>Activar o desactivar (<c>active</c>) o cambiar el valor (<c>value</c>). Queda en el historial.</summary>
    [HttpPatch("{ruleId}")]
    public async Task<ActionResult<RuleStateDto>> Change(Guid complexId, string ruleId, ChangeRuleRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(new ChangeRuleCommand(complexId, ruleId, body.Active, body.Value, body.ConfirmBylaws, body.ConfirmAuthorization), ct));

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<RuleChangeDto>>> History(Guid complexId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetRuleHistoryQuery(complexId), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

public sealed record ChangeRuleRequest(bool? Active, int? Value, bool ConfirmBylaws = false, bool ConfirmAuthorization = false);
