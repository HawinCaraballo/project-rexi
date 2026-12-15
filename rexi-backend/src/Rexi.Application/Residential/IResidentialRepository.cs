using Rexi.Application.Common;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential;

/// <summary>Fila de «Mis conjuntos»: el conteo y la suma salen de la base sin traer las unidades.</summary>
public sealed record ComplexListRow(Guid Id, string Name, string City, FeeMethod FeeMethod, int Units, decimal CoefficientSum);

/// <summary>Torre con su número de unidades.</summary>
public sealed record TowerRow(Guid Id, string Name, int Floors, int Units);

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
    Task<bool> UnitExistsAsync(Guid towerId, string number, CancellationToken ct);
    void AddUnit(Unit unit);

    Task SaveChangesAsync(CancellationToken ct);
}
