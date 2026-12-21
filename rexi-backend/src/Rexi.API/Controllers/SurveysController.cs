using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Surveys;
using Rexi.Domain.Announcements;

namespace Rexi.API.Controllers;

/// <summary>Encuestas de la administradora (openspec/changes/encuestas-votaciones): consultivas, no vinculantes. Nunca devuelve quién votó qué.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/surveys")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class SurveysController(ISender sender) : ControllerBase
{
    public sealed record CreateRequest(string? Question, IReadOnlyList<string>? Options, AudienceKind Audience, IReadOnlyList<Guid>? TowerIds, DateTimeOffset? ClosesAt);

    public sealed record ReasonRequest(string? Reason);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SurveyRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SurveyRowDto>>> List(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new ListSurveysQuery(complexId), ct));

    /// <summary>Conteo y porcentaje por opción y participación (votos entre unidades de la audiencia).</summary>
    [HttpGet("{id:guid}", Name = "GetSurvey")]
    [ProducesResponseType<SurveyDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SurveyDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetSurveyQuery(complexId, id), ct));

    [HttpPost]
    [ProducesResponseType<SurveyDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SurveyDetailDto>> Create(Guid complexId, CreateRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new CreateSurveyCommand(complexId, body.Question, body.Options, body.Audience, body.TowerIds, body.ClosesAt), ct);
        return result.IsSuccess ? CreatedAtRoute("GetSurvey", new { complexId, id = result.Value!.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Cierra antes de tiempo: deja de aceptar votos y los residentes ven los resultados.</summary>
    [HttpPost("{id:guid}/close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Close(Guid complexId, Guid id, CancellationToken ct) => Done(await sender.Send(new CloseSurveyCommand(complexId, id), ct));

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cancel(Guid complexId, Guid id, ReasonRequest body, CancellationToken ct) =>
        Done(await sender.Send(new CancelSurveyCommand(complexId, id, body.Reason), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}

/// <summary>Encuestas del residente: las de su audiencia y votar por su unidad.</summary>
[ApiController]
[Route("api/v1/me/surveys")]
[Authorize(Policy = Policies.Resident)]
public sealed class MySurveysController(ISender sender) : ControllerBase
{
    public sealed record VoteRequest(Guid? OptionId, Guid? UnitId);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MySurveyDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MySurveyDto>>> List(CancellationToken ct)
    {
        var result = await sender.Send(new ListMySurveysQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Vota o cambia el voto de la unidad hasta el cierre. <c>403</c> fuera de la audiencia, <c>409</c> si ya cerró.</summary>
    [HttpPut("{id:guid}/vote")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Vote(Guid id, VoteRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new VoteSurveyCommand(id, body.OptionId, body.UnitId), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }
}
