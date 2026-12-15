using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Pqrs;
using Rexi.Domain.Pqrs;

namespace Rexi.API.Controllers;

/// <summary>A6 PQRS de la administradora (E08 › CU-1.08.06 y .07).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/pqrs")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexPqrsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PqrsRowDto>>> List(Guid complexId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetPqrsInboxQuery(complexId), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PqrsDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await mediator.Send(new GetPqrsQuery(complexId, id), ct));

    /// <summary>Responder: queda respondida y el residente confirma o reabre.</summary>
    [HttpPost("{id:guid}/answer")]
    public async Task<IActionResult> Answer(Guid complexId, Guid id, PqrsTextRequest body, CancellationToken ct) =>
        Done(await mediator.Send(new AnswerPqrsCommand(complexId, id, true, body.Text), ct));

    /// <summary>Dejar en trámite: sigue abierta, la nota es opcional.</summary>
    [HttpPost("{id:guid}/note")]
    public async Task<IActionResult> Note(Guid complexId, Guid id, PqrsTextRequest body, CancellationToken ct) =>
        Done(await mediator.Send(new AnswerPqrsCommand(complexId, id, false, body.Text), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}

/// <summary>C5 PQRS del residente (E08 › CU-1.08.05 y .08).</summary>
[ApiController]
[Route("api/v1/me/pqrs")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyPqrsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PqrsRowDto>>> List(CancellationToken ct) =>
        Reply(await mediator.Send(new GetMyPqrsQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PqrsDetailDto>> Get(Guid id, CancellationToken ct) =>
        Reply(await mediator.Send(new GetMyPqrsDetailQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<FiledPqrsDto>> File(FilePqrsRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(new FilePqrsCommand(body.UnitId, body.Type, body.Category, body.Text, body.LinkedToId), ct));

    /// <summary>«Sí, quedó resuelta».</summary>
    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct) => Done(await mediator.Send(new ConfirmPqrsCommand(id), ct));

    /// <summary>Deshacer el cierre desde el aviso.</summary>
    [HttpDelete("{id:guid}/confirm")]
    public async Task<IActionResult> UndoConfirm(Guid id, CancellationToken ct) => Done(await mediator.Send(new UndoConfirmPqrsCommand(id), ct));

    [HttpPost("{id:guid}/reopen")]
    public async Task<IActionResult> Reopen(Guid id, PqrsTextRequest body, CancellationToken ct) =>
        Done(await mediator.Send(new ReopenPqrsCommand(id, body.Text), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}

public sealed record PqrsTextRequest(string? Text);

public sealed record FilePqrsRequest(Guid? UnitId, PqrsType? Type, PqrsCategory? Category, string? Text, Guid? LinkedToId);
