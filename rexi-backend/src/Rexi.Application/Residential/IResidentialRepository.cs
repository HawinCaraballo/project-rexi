using Rexi.Application.Common;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential;

/// <summary>Fila de «Mis conjuntos»: el conteo y la suma salen de la base sin traer las unidades.</summary>
public sealed record ComplexListRow(Guid Id, string Name, string City, FeeMethod FeeMethod, int Units, decimal CoefficientSum);

/// <summary>Torre con su número de unidades.</summary>
public sealed record TowerRow(Guid Id, string Name, int Floors, int Units);

/// <summary>Unidad donde vive un residente (E06), con el nombre de su torre.</summary>
public sealed record ResidencyRow(Guid ComplexId, Guid UnitId, string TowerName, string Number, ResidentRelation Relation);

/// <summary>Acceso a datos del módulo residential. Lo implementa Infrastructure con EF Core.</summary>
public interface IResidentialRepository
{
    /// <summary>Conjuntos activos; con <paramref name="managerId"/>, solo los que esa persona administra.</summary>
    Task<IReadOnlyList<ComplexListRow>> ListComplexesAsync(Guid? managerId, CancellationToken ct);
    Task<Complex?> GetComplexAsync(Guid complexId, CancellationToken ct);
    Task<bool> IsManagerAsync(Guid complexId, Guid userId, CancellationToken ct);
    void AddComplex(Complex complex, Guid managerId);

    Task<IReadOnlyList<TowerRow>> GetTowersAsync(Guid complexId, CancellationToken ct);
    Task<Tower?> GetTowerAsync(Guid towerId, CancellationToken ct);
    Task<Tower?> FindTowerByNameAsync(Guid complexId, string name, CancellationToken ct);
    void AddTower(Tower tower);

    Task<int> CountUnitsAsync(Guid complexId, CancellationToken ct);
    /// <summary>Suma de coeficientes (unidad + parqueadero + depósito) de las unidades activas, sin contar <paramref name="exceptUnitId"/>.</summary>
    Task<decimal> CoefficientSumAsync(Guid complexId, Guid? exceptUnitId, CancellationToken ct);
    Task<PagedResult<Unit>> GetUnitsPageAsync(Guid complexId, Guid? towerId, int page, int pageSize, CancellationToken ct);
    Task<Unit?> GetUnitAsync(Guid unitId, CancellationToken ct);
    /// <summary>Unidad del residente; null si aún no tiene una vinculada.</summary>
    Task<ResidencyRow?> GetResidencyAsync(Guid userId, CancellationToken ct);
    /// <summary>Nombre del propietario de cada unidad del conjunto que tiene uno vinculado.</summary>
    Task<Dictionary<Guid, string>> GetOwnerNamesAsync(Guid complexId, CancellationToken ct);
    Task<bool> UnitExistsAsync(Guid towerId, string number, CancellationToken ct);
    void AddUnit(Unit unit);

    /// <summary>Torres y unidades activas del conjunto, con seguimiento para actualizarlas (importación).</summary>
    Task<IReadOnlyList<Tower>> GetTowerEntitiesAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Unit>> GetUnitEntitiesAsync(Guid complexId, CancellationToken ct);

    void AddImport(StructureImport import);
    Task<StructureImport?> GetImportAsync(Guid importId, CancellationToken ct);
    /// <summary>El borrador más reciente del conjunto, para retomar la vista previa.</summary>
    Task<StructureImport?> GetDraftAsync(Guid complexId, CancellationToken ct);
    /// <summary>La última importación confirmada del conjunto (para avisar de sus filas pendientes).</summary>
    Task<StructureImport?> GetLastConfirmedAsync(Guid complexId, CancellationToken ct);
    /// <summary>Descarta los borradores del conjunto: solo hay uno vivo a la vez.</summary>
    Task DiscardDraftsAsync(Guid complexId, CancellationToken ct);

    /// <summary>Guarda. Si otro cambio llegó primero, lanza <see cref="Common.Exceptions.ConflictException"/>.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
