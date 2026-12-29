using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Incidents;
using Rexi.Domain.Incidents;

namespace Rexi.API.Controllers;

/// <summary>Bandeja de novedades de la administradora (openspec/changes/reportes-novedades-ia; *Supuesto* hasta que el CEO apruebe el alcance).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/incidents")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class IncidentsController(ISender sender) : ControllerBase
{
    public sealed record StatusRequest(IncidentStatus? Status, string? Note);

    public sealed record PriorityRequest(IncidentPriority? Priority, IncidentCategory? Category);

    public sealed record NoteRequest(string? Note);

    /// <summary>Más urgente primero y, a igual prioridad, lo más antiguo; filtra por estado.</summary>
    [HttpGet]
    [ProducesResponseType<IncidentPageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IncidentPageDto>> List(Guid complexId, IncidentStatus? status, CancellationToken ct, int page = 1, int pageSize = 20) =>
        Reply(await sender.Send(new ListIncidentsQuery(complexId, status, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<IncidentDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidentDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new GetIncidentQuery(complexId, id), ct));

    /// <summary>Pasa a <c>inReview</c>, <c>attended</c> o <c>discarded</c>. Una transición que no existe responde 409 y explica el siguiente paso.</summary>
    [HttpPost("{id:guid}/status")]
    [ProducesResponseType<IncidentDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IncidentDetailDto>> Status(Guid complexId, Guid id, StatusRequest body, CancellationToken ct) =>
        body.Status is null ? this.ToProblem(new Error(ErrorKind.Validation, "Elige el estado")) : Reply(await sender.Send(new ChangeIncidentStatusCommand(complexId, id, body.Status.Value, body.Note), ct));

    /// <summary>Deshace el último cambio de estado en el primer minuto.</summary>
    [HttpPost("{id:guid}/undo")]
    [ProducesResponseType<IncidentDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IncidentDetailDto>> Undo(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new UndoIncidentStatusCommand(complexId, id), ct));

    /// <summary>Corrige la prioridad (y la categoría): queda quién la cambió y la sugerencia original.</summary>
    [HttpPut("{id:guid}/priority")]
    [ProducesResponseType<IncidentDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IncidentDetailDto>> Priority(Guid complexId, Guid id, PriorityRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ChangeIncidentPriorityCommand(complexId, id, body.Priority, body.Category), ct));

    [HttpPost("{id:guid}/notes")]
    [ProducesResponseType<IncidentDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IncidentDetailDto>> Note(Guid complexId, Guid id, NoteRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new AddIncidentNoteCommand(complexId, id, body.Note), ct));

    [HttpGet("{id:guid}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Photo(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetIncidentPhotoQuery(complexId, id), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>El residente reporta novedades y sigue las suyas.</summary>
[ApiController]
[Route("api/v1/me/incidents")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyIncidentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MyIncidentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MyIncidentDto>>> List(CancellationToken ct)
    {
        var result = await sender.Send(new ListMyIncidentsQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Multipart con <c>location</c>, <c>description</c> (10 caracteres o más), <c>photo</c> opcional y <c>complexId</c> si está en más de un conjunto.</summary>
    [HttpPost]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<MyIncidentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MyIncidentDto>> Report(IFormFile? photo, [FromForm] Guid? complexId, [FromForm] string? location, [FromForm] string? description, CancellationToken ct)
    {
        if (FineFiles.Check(photo, support: false, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = photo is { Length: > 0 } ? photo.OpenReadStream() : null;
        var result = await sender.Send(new ReportMyIncidentCommand(complexId, location, description, stream, ext), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }
}

/// <summary>Portería reporta una novedad durante su turno.</summary>
[ApiController]
[Route("api/v1/gate/incidents")]
[Authorize(Policy = Policies.Gate)]
public sealed class GateIncidentsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<MyIncidentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MyIncidentDto>> Report(IFormFile? photo, [FromForm] string? location, [FromForm] string? description, CancellationToken ct)
    {
        if (FineFiles.Check(photo, support: false, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = photo is { Length: > 0 } ? photo.OpenReadStream() : null;
        var result = await sender.Send(new ReportGateIncidentCommand(location, description, stream, ext), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }
}
