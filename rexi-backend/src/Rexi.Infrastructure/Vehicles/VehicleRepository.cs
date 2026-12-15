using Microsoft.EntityFrameworkCore;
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

    public void Add(Vehicle vehicle) => db.Vehicles.Add(vehicle);

    public void Remove(Vehicle vehicle) => db.Vehicles.Remove(vehicle);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
