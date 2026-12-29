using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Fines;
using Rexi.Domain.Fines;

namespace Rexi.API.Controllers;

/// <summary>Reglas de los archivos de multas: 10 MB y los formatos de los comprobantes (*Supuesto*).</summary>
internal static class FineFiles
{
    public const long MaxBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> Photos = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".heic", ".webp" };
    private static readonly HashSet<string> Supports = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };

    /// <summary>Devuelve el error si el archivo no sirve, o null (y su extensión) si está bien o no hay archivo.</summary>
    public static Error? Check(IFormFile? file, bool support, out string ext)
    {
        ext = Path.GetExtension(file?.FileName ?? "").ToLowerInvariant();
        if (file is not { Length: > 0 }) return null;
        if (!(support ? Supports : Photos).Contains(ext))
            return new Error(ErrorKind.Validation, support ? "Sube un PDF, JPG o PNG" : "Sube una foto en JPG, PNG, HEIC o WEBP");
        return file.Length > MaxBytes ? new Error(ErrorKind.Validation, "El archivo pesa más de 10 MB.") : null;
    }
}

/// <summary>Portería propone multas (openspec/specs/fines). Nunca ve valores. El conjunto sale del token del vigilante.</summary>
[ApiController]
[Route("api/v1/gate/fines")]
[Authorize(Policy = Policies.Gate)]
public sealed class GateFinesController(ISender sender) : ControllerBase
{
    /// <summary>Las multas que propuso quien pregunta, de la más reciente a la más antigua.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FineRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FineRowDto>>> List(CancellationToken ct) => Reply(await sender.Send(new ListGateFinesQuery(), ct));

    [HttpGet("{id:guid}", Name = "GetGateFine")]
    [ProducesResponseType<FineDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FineDetailDto>> Get(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetGateFineQuery(id), ct));

    /// <summary>Multipart con <c>unitId</c>, <c>offense</c>, <c>description</c> y <c>photo</c> opcional. Queda «Por aprobar», sin valor.</summary>
    [HttpPost]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<FineDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<FineDetailDto>> Propose(
        IFormFile? photo, [FromForm] Guid? unitId, [FromForm] string? offense, [FromForm] string? description, CancellationToken ct)
    {
        if (FineFiles.Check(photo, support: false, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = photo is { Length: > 0 } ? photo.OpenReadStream() : null;
        var result = await sender.Send(new ProposeFineCommand(unitId, offense, description, stream, ext), ct);
        return result.IsSuccess ? CreatedAtRoute("GetGateFine", new { id = result.Value!.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Multas de la administradora: lista, detalle con historial, decidir, anular y apelaciones.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/fines")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexFinesController(ISender sender) : ControllerBase
{
    public sealed record AmountRequest(decimal? Amount);

    public sealed record ReasonRequest(string? Reason);

    /// <summary>Página filtrable por <c>status</c> y <c>towerId</c>, con el contador de «Por aprobar».</summary>
    [HttpGet]
    [ProducesResponseType<FineListDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FineListDto>> List(
        Guid complexId, [FromQuery] FineStatus? status = null, [FromQuery] Guid? towerId = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Reply(await sender.Send(new ListFinesQuery(complexId, status, towerId, page, pageSize), ct));

    /// <summary>Bandeja de apelaciones, de la más antigua a la más reciente.</summary>
    [HttpGet("appeals")]
    [ProducesResponseType<IReadOnlyList<FineRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FineRowDto>>> Appeals(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new ListAppealsQuery(complexId), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<FineDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FineDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetFineQuery(complexId, id), ct));

    /// <summary>Aprueba con el valor en pesos (mayor que cero). 409 si ya no está «Por aprobar».</summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(Guid complexId, Guid id, AmountRequest body, CancellationToken ct) =>
        Done(await sender.Send(new DecideFineCommand(complexId, id, FineDecision.Approve, body.Amount, null), ct));

    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(Guid complexId, Guid id, ReasonRequest body, CancellationToken ct) =>
        Done(await sender.Send(new DecideFineCommand(complexId, id, FineDecision.Reject, null, body.Reason), ct));

    /// <summary>Anula una multa que aún no se cobró en una cuota enviada.</summary>
    [HttpPost("{id:guid}/annul")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Annul(Guid complexId, Guid id, ReasonRequest body, CancellationToken ct) =>
        Done(await sender.Send(new DecideFineCommand(complexId, id, FineDecision.Annul, null, body.Reason), ct));

    /// <summary>Acepta la apelación: la multa queda «Sin efecto».</summary>
    [HttpPost("{id:guid}/appeal/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AcceptAppeal(Guid complexId, Guid id, ReasonRequest body, CancellationToken ct) =>
        Done(await sender.Send(new ResolveAppealCommand(complexId, id, true, body.Reason), ct));

    /// <summary>Rechaza la apelación: la multa queda «Firme».</summary>
    [HttpPost("{id:guid}/appeal/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectAppeal(Guid complexId, Guid id, ReasonRequest body, CancellationToken ct) =>
        Done(await sender.Send(new ResolveAppealCommand(complexId, id, false, body.Reason), ct));

    /// <summary>Deshace la última decisión en el primer minuto. No aplica a una multa anulada.</summary>
    [HttpPost("{id:guid}/undo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Undo(Guid complexId, Guid id, CancellationToken ct) =>
        Done(await sender.Send(new UndoFineDecisionCommand(complexId, id), ct));

    /// <summary>Foto de evidencia del vigilante.</summary>
    [HttpGet("{id:guid}/evidence")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Evidence(Guid complexId, Guid id, CancellationToken ct) => FileOf(complexId, id, false, ct);

    /// <summary>Soporte que adjuntó el residente a su apelación.</summary>
    [HttpGet("{id:guid}/appeal-file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> AppealFile(Guid complexId, Guid id, CancellationToken ct) => FileOf(complexId, id, true, ct);

    private async Task<IActionResult> FileOf(Guid complexId, Guid id, bool appeal, CancellationToken ct)
    {
        var result = await sender.Send(new GetFineFileQuery(complexId, id, appeal), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}

/// <summary>Mis multas del residente: las de su unidad, sin «Por aprobar» ni «Rechazada». Apelar.</summary>
[ApiController]
[Route("api/v1/me/fines")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyFinesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FineRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FineRowDto>>> List(CancellationToken ct) => Reply(await sender.Send(new ListMyFinesQuery(), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<FineDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FineDetailDto>> Get(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetMyFineQuery(id), ct));

    /// <summary>Multipart con <c>reason</c> y <c>file</c> opcional (PDF, JPG o PNG). Una sola vez y dentro del plazo.</summary>
    [HttpPost("{id:guid}/appeal")]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Appeal(Guid id, IFormFile? file, [FromForm] string? reason, CancellationToken ct)
    {
        if (FineFiles.Check(file, support: true, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = file is { Length: > 0 } ? file.OpenReadStream() : null;
        var result = await sender.Send(new AppealFineCommand(id, reason, stream, ext), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
