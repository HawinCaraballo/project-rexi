using Rexi.Domain.Common;

namespace Rexi.Domain.Residential;

/// <summary>
/// Unidad privada (apartamento, casa o local). Torre + número es la llave de la re-importación:
/// no cambian al editar (E01 › CU-1.01.07).
/// </summary>
public sealed class Unit : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public Guid TowerId { get; init; }
    public required string Number { get; init; }
    public int? Floor { get; set; }
    public decimal? AreaSqm { get; set; }
    /// <summary>Coeficiente de la unidad en porcentaje (2,8125 = 2,8125 %). Opcional con cuota fija.</summary>
    public decimal? Coefficient { get; set; }
    /// <summary>Coeficiente propio del parqueadero, en porcentaje. 0 si el parqueadero es bien común.</summary>
    public decimal ParkingCoefficient { get; set; }
    /// <summary>Coeficiente propio del depósito, en porcentaje.</summary>
    public decimal StorageCoefficient { get; set; }
    public int AssignedParking { get; set; }
    /// <summary>Identificación de los parqueaderos, por ejemplo P-12. Nunca más que <see cref="AssignedParking"/>.</summary>
    public List<string> ParkingSlots { get; set; } = [];
    public string? Storage { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Lo que la unidad aporta a la suma del conjunto: unidad + parqueadero + depósito.</summary>
    public decimal TotalCoefficient => (Coefficient ?? 0) + ParkingCoefficient + StorageCoefficient;
}
