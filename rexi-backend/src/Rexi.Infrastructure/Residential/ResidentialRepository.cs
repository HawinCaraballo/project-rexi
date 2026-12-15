using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rexi.Application.Common.Exceptions;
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

    public async Task<Dictionary<Guid, string>> GetOwnerNamesAsync(Guid complexId, CancellationToken ct) =>
        (await (from r in db.UnitResidents
                join u in db.Users on r.UserId equals u.Id
                where r.ComplexId == complexId && r.Relation == ResidentRelation.Owner
                select new { r.UnitId, u.FullName }).ToListAsync(ct))
            .GroupBy(x => x.UnitId).ToDictionary(g => g.Key, g => g.First().FullName);

    public Task<ResidencyRow?> GetResidencyAsync(Guid userId, CancellationToken ct) =>
        (from r in db.UnitResidents
         join u in db.Units on r.UnitId equals u.Id
         join t in db.Towers on u.TowerId equals t.Id
         where r.UserId == userId && u.IsActive
         // Con varias unidades del mismo rol, siempre la misma: la primera por torre y número.
         orderby r.Relation, t.Name, u.Number
         select new ResidencyRow(r.ComplexId, u.Id, t.Name, u.Number, r.Relation)).FirstOrDefaultAsync(ct);

    public Task<bool> UnitExistsAsync(Guid towerId, string number, CancellationToken ct) =>
        db.Units.AnyAsync(u => u.TowerId == towerId && u.Number == number, ct);

    public void AddUnit(Unit unit) => db.Units.Add(unit);

    public async Task<IReadOnlyList<Tower>> GetTowerEntitiesAsync(Guid complexId, CancellationToken ct) =>
        await db.Towers.Where(t => t.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<Unit>> GetUnitEntitiesAsync(Guid complexId, CancellationToken ct) =>
        await db.Units.Where(u => u.ComplexId == complexId && u.IsActive).ToListAsync(ct);

    public void AddImport(StructureImport import) => db.StructureImports.Add(import);

    public Task<StructureImport?> GetImportAsync(Guid importId, CancellationToken ct) =>
        db.StructureImports.FirstOrDefaultAsync(i => i.Id == importId, ct);

    public Task<StructureImport?> GetDraftAsync(Guid complexId, CancellationToken ct) =>
        db.StructureImports.Where(i => i.ComplexId == complexId && i.Status == ImportStatus.Draft)
            .OrderByDescending(i => i.CreatedAt).FirstOrDefaultAsync(ct);

    public Task<StructureImport?> GetLastConfirmedAsync(Guid complexId, CancellationToken ct) =>
        db.StructureImports.Where(i => i.ComplexId == complexId && i.Status == ImportStatus.Confirmed)
            .OrderByDescending(i => i.UpdatedAt).FirstOrDefaultAsync(ct);

    public async Task DiscardDraftsAsync(Guid complexId, CancellationToken ct)
    {
        foreach (var draft in await db.StructureImports.Where(i => i.ComplexId == complexId && i.Status == ImportStatus.Draft).ToListAsync(ct))
            draft.Status = ImportStatus.Discarded;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Alguien más cambió esto al mismo tiempo. Revisa y vuelve a intentarlo.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Alguien más cambió la estructura al mismo tiempo. Revisa y vuelve a intentarlo.");
        }
    }
}
