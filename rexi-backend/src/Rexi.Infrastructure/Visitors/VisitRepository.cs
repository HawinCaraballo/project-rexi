using Microsoft.EntityFrameworkCore;
using Rexi.Application.Visitors;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Visitors;

public sealed class VisitRepository(RexiDbContext db) : IVisitRepository
{
    public async Task<IReadOnlyList<Visit>> GetForUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Visits.AsNoTracking().Where(v => v.UnitId == unitId).OrderByDescending(v => v.StartsAt).ToListAsync(ct);

    public Task<Visit?> GetAsync(Guid id, CancellationToken ct) => db.Visits.FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<bool> ShortCodeExistsAsync(string code, CancellationToken ct) => db.Visits.AnyAsync(v => v.ShortCode == code, ct);

    public Task<int> CountParkedAsync(Guid complexId, CancellationToken ct) =>
        db.Visits.CountAsync(v => v.ComplexId == complexId && v.EnteredAt != null && v.ExitedAt == null && v.UsesVisitorParking, ct);

    public async Task<IReadOnlyList<Visit>> InsideAsync(CancellationToken ct) =>
        await db.Visits.Where(v => v.EnteredAt != null && v.ExitedAt == null && v.CancelledAt == null).ToListAsync(ct);

    public void Add(Visit visit) => db.Visits.Add(visit);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
