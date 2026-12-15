using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.Application.Residential.Imports;

public sealed record ImportUpdateDto(int Row, string TowerName, string Number, IReadOnlyList<string> Changes);

/// <summary>Paso 3 «Vista previa» (CU-1.01.04). Con <c>Status = confirmed</c> trae además el resumen del paso 4.</summary>
public sealed record ImportPreviewDto(
    Guid Id, Guid ComplexId, string FileName, ImportStatus Status, FeeMethod FeeMethod, int TotalRows,
    IReadOnlyList<string> NewTowers, IReadOnlyList<ParsedUnit> NewUnits, IReadOnlyList<ImportUpdateDto> Updates,
    int Unchanged, IReadOnlyList<RowError> Errors, IReadOnlyList<UnitRef> MissingInFile,
    decimal CoefficientSum, bool Balanced, decimal? AnnualBudget, ImportSummary? Summary, DateTimeOffset UploadedAt);

internal static class ImportPreview
{
    public static async Task<ImportPreviewDto> BuildAsync(IResidentialRepository repo, Complex complex, StructureImport import, CancellationToken ct)
    {
        var towers = await repo.GetTowerEntitiesAsync(complex.Id, ct);
        var units = await repo.GetUnitEntitiesAsync(complex.Id, ct);
        var a = StructureImportAnalyzer.Analyze(import.Rows, import.AnnualBudget, complex.FeeMethod, towers, units);
        return From(complex, import, a);
    }

    public static ImportPreviewDto From(Complex complex, StructureImport import, ImportAnalysis a) => new(
        import.Id, complex.Id, import.FileName, import.Status, complex.FeeMethod, import.Rows.Count,
        a.NewTowers, a.NewUnits,
        a.Updates.Select(u => new ImportUpdateDto(u.Unit.Row, u.Unit.TowerName, u.Unit.Number, u.Changes)).ToList(),
        a.Unchanged, a.Errors, a.MissingInFile, a.CoefficientSum,
        complex.FeeMethod == FeeMethod.Fixed || Coefficients.IsBalanced(a.CoefficientSum), a.AnnualBudget, import.Summary, import.CreatedAt);

    public static async Task<Result<(Complex, StructureImport)>> LoadAsync(IResidentialRepository repo, ICurrentUser user, Guid importId, CancellationToken ct)
    {
        var import = await repo.GetImportAsync(importId, ct);
        if (import is null) return Result.Failure<(Complex, StructureImport)>(ImportErrors.NotFound);
        var loaded = await ComplexAccess.LoadAsync(repo, user, import.ComplexId, ct);
        return loaded.IsSuccess ? Result.Success((loaded.Value!, import)) : Result.Failure<(Complex, StructureImport)>(ImportErrors.NotFound);
    }
}

/// <summary>Paso 2 «Subir archivo» (CU-1.01.03): lee el archivo y lo guarda como borrador. Reemplaza el borrador anterior.</summary>
public sealed record UploadImportCommand(Guid ComplexId, string FileName, Stream Content, int MaxRows = 5000) : IRequest<Result<ImportPreviewDto>>;

public sealed class UploadImportHandler(IResidentialRepository repo, ICurrentUser user, IStructureFileReader reader)
    : IRequestHandler<UploadImportCommand, Result<ImportPreviewDto>>
{
    public async Task<Result<ImportPreviewDto>> Handle(UploadImportCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ImportPreviewDto>(loaded.Error!);
        var complex = loaded.Value!;

        var ext = Path.GetExtension(request.FileName).ToLowerInvariant();
        if (ext is not (".xlsx" or ".csv")) return Result.Failure<ImportPreviewDto>(ImportErrors.WrongType);

        var file = await reader.ReadAsync(request.Content, request.FileName, ct);
        if (file is null) return Result.Failure<ImportPreviewDto>(ImportErrors.Unreadable);
        if (file.Rows.Count > request.MaxRows) return Result.Failure<ImportPreviewDto>(ImportErrors.TooLarge(request.MaxRows));

        var mapped = StructureFileMapper.Map(file, complex.FeeMethod);
        if (mapped.IsFailure) return Result.Failure<ImportPreviewDto>(mapped.Error!);

        await repo.DiscardDraftsAsync(complex.Id, ct);
        var import = new StructureImport
        {
            ComplexId = complex.Id,
            FileName = Path.GetFileName(request.FileName),
            Rows = mapped.Value!,
            AnnualBudget = file.AnnualBudget,
        };
        repo.AddImport(import);
        await repo.SaveChangesAsync(ct);
        return Result.Success(await ImportPreview.BuildAsync(repo, complex, import, ct));
    }
}

/// <summary>Ver una importación: la vista previa (borrador) o el resumen (confirmada).</summary>
public sealed record GetImportQuery(Guid ImportId) : IRequest<Result<ImportPreviewDto>>;

public sealed class GetImportHandler(IResidentialRepository repo, ICurrentUser user) : IRequestHandler<GetImportQuery, Result<ImportPreviewDto>>
{
    public async Task<Result<ImportPreviewDto>> Handle(GetImportQuery request, CancellationToken ct)
    {
        var loaded = await ImportPreview.LoadAsync(repo, user, request.ImportId, ct);
        if (loaded.IsFailure) return Result.Failure<ImportPreviewDto>(loaded.Error!);
        var (complex, import) = loaded.Value;
        return Result.Success(await ImportPreview.BuildAsync(repo, complex, import, ct));
    }
}

/// <summary>«Una vista previa sin confirmar se puede retomar al volver» (CU-1.01.04).</summary>
public sealed record GetDraftImportQuery(Guid ComplexId) : IRequest<Result<ImportPreviewDto>>;

public sealed class GetDraftImportHandler(IResidentialRepository repo, ICurrentUser user) : IRequestHandler<GetDraftImportQuery, Result<ImportPreviewDto>>
{
    public async Task<Result<ImportPreviewDto>> Handle(GetDraftImportQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ImportPreviewDto>(loaded.Error!);
        var draft = await repo.GetDraftAsync(request.ComplexId, ct);
        if (draft is null) return Result.Failure<ImportPreviewDto>(new Error(ErrorKind.NotFound, "No hay una importación pendiente."));
        return Result.Success(await ImportPreview.BuildAsync(repo, loaded.Value!, draft, ct));
    }
}

/// <summary>
/// Confirmar (CU-1.01.04 → .05): importa solo las filas válidas, crea torres, crea o actualiza unidades y nunca borra.
/// Idempotente: confirmar otra vez devuelve el mismo resumen (E00 › CU-1.00.08).
/// </summary>
public sealed record ConfirmImportCommand(Guid ImportId) : IRequest<Result<ImportPreviewDto>>;

public sealed class ConfirmImportHandler(IResidentialRepository repo, ICurrentUser user, TimeProvider clock, ILogger<ConfirmImportHandler> log)
    : IRequestHandler<ConfirmImportCommand, Result<ImportPreviewDto>>
{
    public async Task<Result<ImportPreviewDto>> Handle(ConfirmImportCommand request, CancellationToken ct)
    {
        var loaded = await ImportPreview.LoadAsync(repo, user, request.ImportId, ct);
        if (loaded.IsFailure) return Result.Failure<ImportPreviewDto>(loaded.Error!);
        var (complex, import) = loaded.Value;
        if (import.Status == ImportStatus.Confirmed) return Result.Success(await ImportPreview.BuildAsync(repo, complex, import, ct));
        if (import.Status != ImportStatus.Draft) return Result.Failure<ImportPreviewDto>(ImportErrors.NotDraft);

        var towers = (await repo.GetTowerEntitiesAsync(complex.Id, ct)).ToList();
        var units = await repo.GetUnitEntitiesAsync(complex.Id, ct);
        var a = StructureImportAnalyzer.Analyze(import.Rows, import.AnnualBudget, complex.FeeMethod, towers, units);

        var byName = towers.ToDictionary(t => t.Name.Trim(), StringComparer.OrdinalIgnoreCase);
        var created = 0;
        foreach (var p in a.NewUnits)
        {
            if (!byName.TryGetValue(p.TowerName.Trim(), out var tower))
            {
                tower = new Tower { ComplexId = complex.Id, Name = p.TowerName.Trim(), CreatedAt = clock.GetUtcNow() };
                repo.AddTower(tower);
                byName[tower.Name] = tower;
                created++;
            }
            var unit = new Unit { ComplexId = complex.Id, TowerId = tower.Id, Number = p.Number.Trim() };
            Apply(p, unit);
            if (unit.Floor > tower.Floors) tower.Floors = unit.Floor.Value;
            repo.AddUnit(unit);
        }

        var unitById = units.ToDictionary(u => u.Id);
        foreach (var up in a.Updates)
        {
            var unit = unitById[up.UnitId];
            Apply(up.Unit, unit);
            var tower = towers.First(t => t.Id == unit.TowerId);
            if (unit.Floor > tower.Floors) tower.Floors = unit.Floor.Value;
        }

        // El presupuesto de la hoja «Conjunto» actualiza el del conjunto (cuota por coeficiente).
        if (complex.FeeMethod == FeeMethod.Coefficient && a.AnnualBudget is { } budget) complex.AnnualBudget = budget;

        var balanced = complex.FeeMethod == FeeMethod.Fixed || Coefficients.IsBalanced(a.CoefficientSum);
        import.Status = ImportStatus.Confirmed;
        import.Summary = new ImportSummary(created, a.NewUnits.Count, a.Updates.Count, a.Errors.Count,
            units.Count + a.NewUnits.Count, a.CoefficientSum, balanced);
        await repo.SaveChangesAsync(ct);
        log.LogInformation("Importación {ImportId} confirmada en {ComplexId}: {Created} nuevas, {Updated} actualizadas, {Errors} con error",
            import.Id, complex.Id, a.NewUnits.Count, a.Updates.Count, a.Errors.Count);
        return Result.Success(ImportPreview.From(complex, import, a));
    }

    private static void Apply(ParsedUnit p, Unit u)
    {
        u.Floor = p.Floor;
        u.AreaSqm = p.AreaSqm;
        u.Coefficient = p.Coefficient;
        u.ParkingCoefficient = p.ParkingCoefficient;
        u.StorageCoefficient = p.StorageCoefficient;
        u.AssignedParking = p.AssignedParking;
        u.ParkingSlots = p.ParkingSlots.ToList();
        u.Storage = p.Storage;
    }
}

/// <summary>«Cancelar»: descarta el borrador.</summary>
public sealed record DiscardImportCommand(Guid ImportId) : IRequest<Result>;

public sealed class DiscardImportHandler(IResidentialRepository repo, ICurrentUser user) : IRequestHandler<DiscardImportCommand, Result>
{
    public async Task<Result> Handle(DiscardImportCommand request, CancellationToken ct)
    {
        var loaded = await ImportPreview.LoadAsync(repo, user, request.ImportId, ct);
        if (loaded.IsFailure) return Result.Failure(loaded.Error!);
        var (_, import) = loaded.Value;
        if (import.Status == ImportStatus.Draft)
        {
            import.Status = ImportStatus.Discarded;
            await repo.SaveChangesAsync(ct);
        }
        return Result.Success();
    }
}

public sealed record FileDownload(string FileName, string ContentType, byte[] Content);

/// <summary>«Descargar filas con error» (CU-1.01.05): las filas tal como vinieron, más el motivo. CSV con «;» para Excel en español.</summary>
public sealed record GetErrorRowsQuery(Guid ImportId) : IRequest<Result<FileDownload>>;

public sealed class GetErrorRowsHandler(IResidentialRepository repo, ICurrentUser user) : IRequestHandler<GetErrorRowsQuery, Result<FileDownload>>
{
    public async Task<Result<FileDownload>> Handle(GetErrorRowsQuery request, CancellationToken ct)
    {
        var loaded = await ImportPreview.LoadAsync(repo, user, request.ImportId, ct);
        if (loaded.IsFailure) return Result.Failure<FileDownload>(loaded.Error!);
        var (complex, import) = loaded.Value;
        var preview = await ImportPreview.BuildAsync(repo, complex, import, ct);
        var reasons = preview.Errors.ToLookup(e => e.Row, e => e.Reason);

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', new[] { "Fila" }.Concat(ImportParsing.Columns).Append("Motivo").Select(Csv)));
        foreach (var r in import.Rows.Where(r => reasons.Contains(r.Row)))
        {
            string?[] cells = [r.Row.ToString(), r.Tower, r.Number, r.Floor, r.Area, r.Coefficient, r.ParkingCoefficient,
                r.StorageCoefficient, r.AssignedParking, r.ParkingSlots, r.Storage, string.Join(". ", reasons[r.Row])];
            sb.AppendLine(string.Join(';', cells.Select(Csv)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var name = Path.GetFileNameWithoutExtension(import.FileName) + "-filas-con-error.csv";
        return Result.Success(new FileDownload(name, "text/csv; charset=utf-8", bytes));
    }

    private static string Csv(string? v)
    {
        v ??= "";
        // Evita que Excel interprete una celda como fórmula.
        if (v.Length > 0 && "=+-@".Contains(v[0]) && !decimal.TryParse(v, out _)) v = "'" + v;
        return v.Contains(';') || v.Contains('"') || v.Contains('\n') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
    }
}

/// <summary>Paso 1 «Plantilla» (CU-1.01.03): la plantilla con el presupuesto del conjunto ya escrito.</summary>
public sealed record GetTemplateQuery(Guid ComplexId) : IRequest<Result<FileDownload>>;

public sealed class GetTemplateHandler(IResidentialRepository repo, ICurrentUser user, IStructureTemplateWriter writer)
    : IRequestHandler<GetTemplateQuery, Result<FileDownload>>
{
    public async Task<Result<FileDownload>> Handle(GetTemplateQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<FileDownload>(loaded.Error!);
        return Result.Success(new FileDownload("plantilla-estructura.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", writer.Write(loaded.Value!.AnnualBudget)));
    }
}
