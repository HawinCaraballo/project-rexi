using Microsoft.EntityFrameworkCore;
using Rexi.Application.Common;
using Rexi.Application.Residential;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Residential;

public sealed class ResidentialRepository(RexiDbContext db) : IResidentialRepository
{
    public async Task<IReadOnlyList<ComplexListRow>> ListComplexesAsync(Guid? managerId, CancellationToken ct)
    {
        var complexes = db.Complexes.AsNoTracking().Where(c => c.IsActive);
        if (managerId is { } id)
            complexes = complexes.Where(c => db.ComplexManagers.Any(m => m.ComplexId == c.Id && m.UserId == id));

        return await complexes
            .OrderBy(c => c.Name)
            .Select(c => new ComplexListRow(
                c.Id, c.Name, c.City, c.FeeMethod,
                db.Units.Count(u => u.ComplexId == c.Id && u.IsActive),
                db.Units.Where(u => u.ComplexId == c.Id && u.IsActive)
                    .Sum(u => (u.Coefficient ?? 0) + u.ParkingCoefficient + u.StorageCoefficient)))
            .ToListAsync(ct);
    }

    public Task<Complex?> GetComplexAsync(Guid complexId, CancellationToken ct) =>
        db.Complexes.FirstOrDefaultAsync(c => c.Id == complexId && c.IsActive, ct);

    public Task<bool> IsManagerAsync(Guid complexId, Guid userId, CancellationToken ct) =>
        db.ComplexManagers.AnyAsync(m => m.ComplexId == complexId && m.UserId == userId, ct);

    public void AddComplex(Complex complex, Guid managerId)
    {
        db.Complexes.Add(complex);
        db.ComplexManagers.Add(new ComplexManager { ComplexId = complex.Id, UserId = managerId });
    }

    public async Task<IReadOnlyList<TowerRow>> GetTowersAsync(Guid complexId, CancellationToken ct) =>
        await db.Towers.AsNoTracking()
            .Where(t => t.ComplexId == complexId)
            .OrderBy(t => t.Name)
            .Select(t => new TowerRow(t.Id, t.Name, t.Floors, db.Units.Count(u => u.TowerId == t.Id && u.IsActive)))
            .ToListAsync(ct);

    public Task<Tower?> GetTowerAsync(Guid towerId, CancellationToken ct) => db.Towers.FirstOrDefaultAsync(t => t.Id == towerId, ct);

    public Task<Tower?> FindTowerByNameAsync(Guid complexId, string name, CancellationToken ct) =>
        db.Towers.FirstOrDefaultAsync(t => t.ComplexId == complexId && t.Name.ToLower() == name.ToLower(), ct);

    public void AddTower(Tower tower) => db.Towers.Add(tower);

    public Task<int> CountUnitsAsync(Guid complexId, CancellationToken ct) =>
        db.Units.CountAsync(u => u.ComplexId == complexId && u.IsActive, ct);

    public async Task<decimal> CoefficientSumAsync(Guid complexId, Guid? exceptUnitId, CancellationToken ct) =>
        await db.Units
            .Where(u => u.ComplexId == complexId && u.IsActive && u.Id != exceptUnitId)
            .SumAsync(u => (u.Coefficient ?? 0) + u.ParkingCoefficient + u.StorageCoefficient, ct);

    public async Task<PagedResult<Unit>> GetUnitsPageAsync(Guid complexId, Guid? towerId, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Units.AsNoTracking().Where(u => u.ComplexId == complexId && u.IsActive);
        if (towerId is { } t) query = query.Where(u => u.TowerId == t);
        var total = await query.CountAsync(ct);
        // Orden natural: torre, piso y número (101, 102… 1001), no alfabético.
        var items = await query
            .OrderBy(u => db.Towers.Where(x => x.Id == u.TowerId).Select(x => x.Name).FirstOrDefault())
            .ThenBy(u => u.Floor)
            .ThenBy(u => u.Number.Length)
            .ThenBy(u => u.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<Unit>(items, page, pageSize, total);
    }

    public Task<Unit?> GetUnitAsync(Guid unitId, CancellationToken ct) =>
        db.Units.FirstOrDefaultAsync(u => u.Id == unitId && u.IsActive, ct);

    public Task<bool> UnitExistsAsync(Guid towerId, string number, CancellationToken ct) =>
        db.Units.AnyAsync(u => u.TowerId == towerId && u.Number == number, ct);

    public void AddUnit(Unit unit) => db.Units.Add(unit);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
