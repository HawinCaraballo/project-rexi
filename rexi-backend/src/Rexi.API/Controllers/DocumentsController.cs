using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Knowledge;
using Rexi.Domain.Knowledge;

namespace Rexi.API.Controllers;

/// <summary>Límite de los archivos de la biblioteca: PDF de hasta 20 MB (se valida en la aplicación, por campo).</summary>
internal static class DocumentUploads
{
    public const long RequestLimit = DocumentErrors.MaxBytes + 64 * 1024;
}

/// <summary>Biblioteca de documentos de la administradora (openspec/changes/chatbot-reglamento; *Supuesto* hasta que el CEO apruebe el alcance).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/documents")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class DocumentsController(ISender sender) : ControllerBase
{
    /// <summary>Todos los documentos del conjunto, retirados incluidos, del más reciente al más antiguo.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DocumentRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentRowDto>>> List(Guid complexId, CancellationToken ct) => Reply(await sender.Send(new ListDocumentsQuery(complexId), ct));

    /// <summary>El documento con su historial de versiones.</summary>
    [HttpGet("{id:guid}", Name = "GetDocument")]
    [ProducesResponseType<DocumentDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DocumentDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new GetDocumentQuery(complexId, id), ct));

    /// <summary>Multipart con <c>title</c>, <c>kind</c>, <c>version</c>, <c>effectiveFrom</c> (AAAA-MM-DD) y <c>file</c> (PDF, 20 MB). Queda vigente.</summary>
    [HttpPost]
    [RequestSizeLimit(DocumentUploads.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentUploads.RequestLimit)]
    [ProducesResponseType<DocumentDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DocumentDetailDto>> Upload(
        Guid complexId, IFormFile? file, [FromForm] string? title, [FromForm] DocumentKind? kind, [FromForm] string? version, [FromForm] DateOnly? effectiveFrom, CancellationToken ct)
    {
        await using var stream = file is { Length: > 0 } ? file.OpenReadStream() : null;
        var result = await sender.Send(new UploadDocumentCommand(complexId, title, kind, version, effectiveFrom, stream, file?.FileName, file?.Length ?? 0), ct);
        return result.IsSuccess ? CreatedAtRoute("GetDocument", new { complexId, id = result.Value!.Document.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Sube una versión nueva: pasa a vigente y la anterior queda en el historial. Multipart con <c>version</c>, <c>effectiveFrom</c> y <c>file</c>.</summary>
    [HttpPost("{id:guid}/versions")]
    [RequestSizeLimit(DocumentUploads.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentUploads.RequestLimit)]
    [ProducesResponseType<DocumentDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DocumentDetailDto>> Version(
        Guid complexId, Guid id, IFormFile? file, [FromForm] string? version, [FromForm] DateOnly? effectiveFrom, CancellationToken ct)
    {
        await using var stream = file is { Length: > 0 } ? file.OpenReadStream() : null;
        var result = await sender.Send(new UploadVersionCommand(complexId, id, version, effectiveFrom, stream, file?.FileName, file?.Length ?? 0), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Retira el documento: deja de verse para los residentes. 409 si ya estaba retirado.</summary>
    [HttpPost("{id:guid}/retire")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Retire(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new RetireDocumentCommand(complexId, id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Deshace el retiro en el primer minuto.</summary>
    [HttpPost("{id:guid}/undo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Undo(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new UndoRetireDocumentCommand(complexId, id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>El PDF vigente, o el de una versión anterior con <c>versionId</c>.</summary>
    [HttpGet("{id:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> File(Guid complexId, Guid id, [FromQuery] Guid? versionId, CancellationToken ct)
    {
        var result = await sender.Send(new DownloadDocumentQuery(complexId, id, versionId), ct);
        return result.IsSuccess ? base.File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Documentos vigentes del conjunto del residente.</summary>
[ApiController]
[Route("api/v1/me/documents")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyDocumentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MyDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MyDocumentDto>>> List(CancellationToken ct)
    {
        var result = await sender.Send(new ListMyDocumentsQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>El PDF vigente. Otro conjunto o retirado responde 404.</summary>
    [HttpGet("{id:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> File(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new DownloadMyDocumentQuery(id), ct);
        return result.IsSuccess ? base.File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }
}
