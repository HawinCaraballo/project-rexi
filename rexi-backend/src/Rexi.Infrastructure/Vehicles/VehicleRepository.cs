using Microsoft.EntityFrameworkCore;
using Rexi.Application.Common;
using Rexi.Application.Vehicles;
using Rexi.Domain.Vehicles;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Vehicles;

public sealed class VehicleRepository(RexiDbContext db) : IVehicleRepository
{
    public async Task<IReadOnlyList<Vehicle>> GetForUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Vehicles.Where(v => v.UnitId == unitId).OrderByDescending(v => v.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Vehicle>> GetActiveForComplexAsync(Guid complexId, CancellationToken ct) =>
        await db.Vehicles
            .Where(v => v.ComplexId == complexId && (v.Status == VehicleStatus.PendingApproval || v.Status == VehicleStatus.Approved))
            .ToListAsync(ct);

    public Task<Vehicle?> GetAsync(Guid vehicleId, CancellationToken ct) => db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId, ct);

    public async Task<PagedResult<AdminVehicleRow>> ListAsync(
        Guid complexId, VehicleView view, Guid? towerId, DateOnly? since, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Vehicles.AsNoTracking().Where(v => v.ComplexId == complexId);
        query = view switch
        {
            VehicleView.Pending => query.Where(v => v.Status == VehicleStatus.PendingApproval),
            VehicleView.Alerts => query.Where(v => v.Status == VehicleStatus.PendingApproval && v.Alerts.Count > 0),
            VehicleView.Approved => query.Where(v => v.Status == VehicleStatus.Approved),
            VehicleView.Rejected => query.Where(v => v.Status == VehicleStatus.Rejected),
            _ => query.Where(v => v.Status == VehicleStatus.Deactivated),
        };
        if (since is { } d)
        {
            // «Registrado desde» es un día de Colombia (UTC−5).
            var from = new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-5));
            query = query.Where(v => v.CreatedAt >= from);
        }
        var rows = from v in query
                   join u in db.Units on v.UnitId equals u.Id
                   join t in db.Towers on u.TowerId equals t.Id
                   where towerId == null || u.TowerId == towerId
                   select new { v, t.Name, u.Number, Resident = db.Users.Where(x => x.Id == v.ResidentUserId).Select(x => x.FullName).FirstOrDefault() };
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(r => r.v.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<AdminVehicleRow>(items.Select(r => new AdminVehicleRow(r.v, r.Name, r.Number, r.Resident)).ToList(), page, pageSize, total);
    }

    public Task<int> CountPendingAsync(Guid complexId, CancellationToken ct) =>
        db.Vehicles.CountAsync(v => v.ComplexId == complexId && v.Status == VehicleStatus.PendingApproval, ct);

    public async Task<AdminVehicleRow?> GetRowAsync(Guid vehicleId, CancellationToken ct)
    {
        var r = await (from v in db.Vehicles
                       join u in db.Units on v.UnitId equals u.Id
                       join t in db.Towers on u.TowerId equals t.Id
                       where v.Id == vehicleId
                       select new { v, t.Name, u.Number, Resident = db.Users.Where(x => x.Id == v.ResidentUserId).Select(x => x.FullName).FirstOrDefault() })
            .FirstOrDefaultAsync(ct);
        return r is null ? null : new AdminVehicleRow(r.v, r.Name, r.Number, r.Resident);
    }

    public async Task<IReadOnlyList<Vehicle>> GetManyAsync(Guid complexId, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.ToList();
        return await db.Vehicles.Where(v => v.ComplexId == complexId && list.Contains(v.Id)).ToListAsync(ct);
    }

    public void Add(Vehicle vehicle) => db.Vehicles.Add(vehicle);

    public void Remove(Vehicle vehicle) => db.Vehicles.Remove(vehicle);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
