using Rexi.Application.Common;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Dtos;

public sealed record ComplexListItemDto(Guid Id, string Name, string City, int Units, StructureStatus StructureStatus);

public sealed record ComplexDto(
    Guid Id, string Name, string Nit, string Address, string City,
    FeeMethod FeeMethod, decimal? AnnualBudget, decimal? FixedMonthlyFee, int PaymentDeadlineDay)
{
    public static ComplexDto From(Complex c) =>
        new(c.Id, c.Name, c.Nit, c.Address, c.City, c.FeeMethod, c.AnnualBudget, c.FixedMonthlyFee, c.PaymentDeadlineDay);
}

public sealed record TowerDto(Guid Id, string Name, int Floors, int Units);

public sealed record UnitDto(
    Guid Id, Guid TowerId, string TowerName, string Number, int? Floor, decimal? AreaSqm,
    decimal? Coefficient, decimal ParkingCoefficient, decimal StorageCoefficient,
    int AssignedParking, IReadOnlyList<string> ParkingSlots, string? Storage)
{
    public static UnitDto From(Unit u, string towerName) => new(
        u.Id, u.TowerId, towerName, u.Number, u.Floor, u.AreaSqm, u.Coefficient, u.ParkingCoefficient,
        u.StorageCoefficient, u.AssignedParking, u.ParkingSlots, u.Storage);
}

/// <summary>Lo que falta para poder cobrar. Lo usan la estructura (A2) y el aviso del inicio (A1, CU-1.01.08).</summary>
public sealed record StructureWarnings(bool CoefficientsUnbalanced, bool FeeValueMissing)
{
    public bool Any => CoefficientsUnbalanced || FeeValueMissing;
}

/// <summary>Filas con error que la última importación dejó sin cargar (CU-1.01.06-05). Se descargan con error-rows.</summary>
public sealed record PendingImportDto(Guid ImportId, int Rows);

/// <summary>A2 Estructura (CU-1.01.06).</summary>
public sealed record StructureDto(
    ComplexDto Complex,
    StructureStatus Status,
    IReadOnlyList<TowerDto> Towers,
    int UnitCount,
    decimal CoefficientSum,
    StructureWarnings Warnings,
    PagedResult<UnitDto> Units,
    PendingImportDto? PendingImport = null);
