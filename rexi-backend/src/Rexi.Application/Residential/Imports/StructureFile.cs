using Rexi.Application.Common;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Imports;

/// <summary>El archivo leído: encabezados de la hoja de unidades, una fila por renglón con datos y el presupuesto de la hoja «Conjunto».</summary>
public sealed record StructureFile(IReadOnlyList<string> Headers, IReadOnlyList<StructureFileRow> Rows, string? AnnualBudget);

/// <summary>Una fila con el texto de cada celda, por encabezado tal como vino.</summary>
public sealed record StructureFileRow(int Row, IReadOnlyDictionary<string, string> Cells);

/// <summary>Lee .xlsx y .csv (Infrastructure). Devuelve null si el archivo no se puede abrir.</summary>
public interface IStructureFileReader
{
    Task<StructureFile?> ReadAsync(Stream content, string fileName, CancellationToken ct);
}

/// <summary>Arma la plantilla .xlsx para descargar (Infrastructure).</summary>
public interface IStructureTemplateWriter
{
    byte[] Write(decimal? annualBudget);
}

/// <summary>Convierte el archivo en filas de la plantilla, o dice qué columna falta.</summary>
public static class StructureFileMapper
{
    public static Result<List<ImportRow>> Map(StructureFile file, FeeMethod method)
    {
        var index = new Dictionary<string, string>();
        foreach (var h in file.Headers) index.TryAdd(ImportParsing.Key(h), h);

        var required = new List<string> { ImportParsing.Tower, ImportParsing.Number };
        if (method == FeeMethod.Coefficient) required.Add(ImportParsing.Coefficient);
        var missing = required.FirstOrDefault(c => !index.ContainsKey(ImportParsing.Key(c)));
        if (missing is not null) return Result.Failure<List<ImportRow>>(ImportErrors.MissingColumn(missing));

        var rows = new List<ImportRow>();
        foreach (var r in file.Rows)
        {
            // Columna ausente = null (no se toca al re-importar); celda vacía = "".
            string? Cell(string column) =>
                index.TryGetValue(ImportParsing.Key(column), out var header) ? (r.Cells.GetValueOrDefault(header) ?? "").Trim() : null;

            var row = new ImportRow(r.Row, Cell(ImportParsing.Tower), Cell(ImportParsing.Number), Cell(ImportParsing.Floor),
                Cell(ImportParsing.Area), Cell(ImportParsing.Coefficient), Cell(ImportParsing.ParkingCoefficient),
                Cell(ImportParsing.StorageCoefficient), Cell(ImportParsing.AssignedParking), Cell(ImportParsing.ParkingSlots),
                Cell(ImportParsing.Storage));
            if (new[] { row.Tower, row.Number, row.Floor, row.Area, row.Coefficient, row.ParkingCoefficient, row.StorageCoefficient,
                    row.AssignedParking, row.ParkingSlots, row.Storage }.All(string.IsNullOrEmpty))
                continue;
            rows.Add(row);
        }
        if (rows.Count == 0) return Result.Failure<List<ImportRow>>(ImportErrors.NoRows);
        return Result.Success(rows);
    }
}

public static class ImportErrors
{
    public const string UnreadableCode = "archivo-ilegible";

    public static Error MissingColumn(string column) => new(ErrorKind.Validation,
        $"No pudimos leerlo: Falta la columna «{column}». Copia tus datos en la plantilla y súbela de nuevo.",
        Extensions: new Dictionary<string, object?> { ["code"] = UnreadableCode, ["missingColumn"] = column });

    public static readonly Error Unreadable = new(ErrorKind.Validation,
        "No pudimos leerlo. Copia tus datos en la plantilla y súbela de nuevo.",
        Extensions: new Dictionary<string, object?> { ["code"] = UnreadableCode });

    public static readonly Error NoRows = new(ErrorKind.Validation,
        "El archivo no tiene unidades. Copia tus datos en la plantilla y súbela de nuevo.",
        Extensions: new Dictionary<string, object?> { ["code"] = UnreadableCode });

    public static readonly Error WrongType = new(ErrorKind.Validation, "Elige el archivo de Excel o CSV");

    public static Error TooLarge(int maxRows) => new(ErrorKind.Validation,
        $"El archivo tiene más de {maxRows:N0} filas. Pártelo en varios y súbelos uno por uno.");

    public static readonly Error NotFound = new(ErrorKind.NotFound, "No encontramos esa importación.");
    public static readonly Error NotDraft = new(ErrorKind.Conflict, "Esta importación ya no se puede confirmar. Sube el archivo de nuevo.");
}
