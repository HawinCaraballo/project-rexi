using Rexi.Domain.Common;

namespace Rexi.Domain.Residential;

public enum ImportStatus
{
    /// <summary>Leída, con vista previa. Nada se importa hasta confirmar; se puede retomar.</summary>
    Draft,
    Confirmed,
    /// <summary>Cancelada, o reemplazada por un archivo nuevo.</summary>
    Discarded,
}

/// <summary>Una fila de la plantilla tal como vino en el archivo, sin interpretar (texto de cada celda).</summary>
public sealed record ImportRow(
    int Row, string? Tower, string? Number, string? Floor, string? Area, string? Coefficient,
    string? ParkingCoefficient, string? StorageCoefficient, string? AssignedParking, string? ParkingSlots, string? Storage);

/// <summary>Lo que dejó una importación confirmada (paso 4 «Resumen»). Se guarda para responder igual si se confirma dos veces.</summary>
public sealed record ImportSummary(int TowersCreated, int UnitsCreated, int UnitsUpdated, int PendingErrors, int UnitsInComplex, decimal CoefficientSum, bool Balanced);

/// <summary>
/// Importación de la estructura desde la plantilla (E01 › CU-1.01.03 a .05, T-1.01.01). Se guarda como borrador
/// con las filas del archivo; la vista previa se calcula contra la estructura actual cada vez que se pide.
/// </summary>
public sealed class StructureImport : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public required string FileName { get; init; }
    public ImportStatus Status { get; set; } = ImportStatus.Draft;
    public List<ImportRow> Rows { get; init; } = [];
    /// <summary>Presupuesto anual de la hoja «Conjunto», tal como vino.</summary>
    public string? AnnualBudget { get; init; }
    public ImportSummary? Summary { get; set; }
}
