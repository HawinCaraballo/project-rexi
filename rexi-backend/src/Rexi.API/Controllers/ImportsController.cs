using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Residential.Imports;

namespace Rexi.API.Controllers;

/// <summary>
/// Importar la estructura desde la plantilla (E01 › CU-1.01.03 a .05): plantilla, subir, vista previa,
/// confirmar y filas con error. Nada se importa hasta confirmar.
/// </summary>
[ApiController]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ImportsController(ISender sender, IConfiguration config) : ControllerBase
{
    /// <summary>*Dato pendiente* de ingeniería: tamaño máximo y filas por archivo. Por ahora 5 MB y 5.000 filas (configurables).</summary>
    private const long MaxBytes = 5 * 1024 * 1024;

    [HttpGet("api/v1/complexes/{complexId:guid}/structure-template")]
    public async Task<IActionResult> Template(Guid complexId, CancellationToken ct) =>
        Download(await sender.Send(new GetTemplateQuery(complexId), ct));

    /// <summary>Sube el archivo (.xlsx o .csv, campo <c>file</c>) y devuelve la vista previa. Reemplaza el borrador anterior.</summary>
    [HttpPost("api/v1/complexes/{complexId:guid}/imports")]
    [RequestSizeLimit(MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxBytes + 64 * 1024)]
    public async Task<ActionResult<ImportPreviewDto>> Upload(Guid complexId, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return this.ToProblem(ImportErrors.WrongType);
        if (file.Length > MaxBytes) return this.ToProblem(new Application.Common.Error(Application.Common.ErrorKind.Validation,
            "El archivo pesa más de 5 MB. Pártelo en varios y súbelos uno por uno."));

        await using var stream = file.OpenReadStream();
        var maxRows = config.GetValue("Import:MaxRows", 5000);
        var result = await sender.Send(new UploadImportCommand(complexId, file.FileName, stream, maxRows), ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Retomar: la vista previa pendiente del conjunto, o 404 si no hay.</summary>
    [HttpGet("api/v1/complexes/{complexId:guid}/imports/draft")]
    public async Task<ActionResult<ImportPreviewDto>> Draft(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new GetDraftImportQuery(complexId), ct));

    [HttpGet("api/v1/imports/{id:guid}")]
    public async Task<ActionResult<ImportPreviewDto>> Get(Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetImportQuery(id), ct));

    /// <summary>Confirmar: importa las filas válidas. Idempotente: repetirlo devuelve el mismo resumen.</summary>
    [HttpPost("api/v1/imports/{id:guid}/confirm")]
    public async Task<ActionResult<ImportPreviewDto>> Confirm(Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new ConfirmImportCommand(id), ct));

    /// <summary>Cancelar: descarta el borrador.</summary>
    [HttpDelete("api/v1/imports/{id:guid}")]
    public async Task<IActionResult> Discard(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new DiscardImportCommand(id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpGet("api/v1/imports/{id:guid}/error-rows")]
    public async Task<IActionResult> ErrorRows(Guid id, CancellationToken ct) =>
        Download(await sender.Send(new GetErrorRowsQuery(id), ct));

    private IActionResult Download(Application.Common.Result<FileDownload> result) =>
        result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);

    private ActionResult<T> Reply<T>(Application.Common.Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
