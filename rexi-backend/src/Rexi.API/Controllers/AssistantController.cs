using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Knowledge;

namespace Rexi.API.Controllers;

public sealed record AskAssistantRequest(string? Question, Guid? ComplexId);

/// <summary>Bot del reglamento para el residente (openspec/changes/chatbot-reglamento): responde solo con los documentos vigentes de su conjunto.</summary>
[ApiController]
[Route("api/v1/me/assistant")]
[Authorize(Policy = Policies.Resident)]
public sealed class AssistantController(ISender sender) : ControllerBase
{
    /// <summary>Si el bot está disponible y cuántas preguntas quedan hoy.</summary>
    [HttpGet]
    [ProducesResponseType<AssistantStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AssistantStatusDto>> Status(CancellationToken ct)
    {
        var result = await sender.Send(new GetAssistantStatusQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>
    /// Pregunta sobre los documentos. <c>kind</c>: <c>answered</c> con sus citas, <c>notFound</c> o <c>personalData</c>.
    /// 429 con <c>resetsAt</c> al pasar el límite diario; 503 si la IA no responde (no descuenta la pregunta).
    /// </summary>
    [HttpPost("questions")]
    [ProducesResponseType<AssistantReplyDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AssistantReplyDto>> Ask(AskAssistantRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new AskAssistantCommand(body.Question, body.ComplexId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}

/// <summary>Lo que los residentes preguntaron y los documentos no responden, para la administradora.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/assistant")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexAssistantController(ISender sender) : ControllerBase
{
    /// <summary>Las últimas 100 preguntas sin respuesta, sin identificar a quien preguntó.</summary>
    [HttpGet("unanswered")]
    [ProducesResponseType<UnansweredQuestionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UnansweredQuestionsDto>> Unanswered(Guid complexId, CancellationToken ct)
    {
        var result = await sender.Send(new ListUnansweredQuestionsQuery(complexId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
