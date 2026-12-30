using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rexi.Application.Gate;
using Rexi.Domain.Gate;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Gate;

public sealed class GateShiftRepository(RexiDbContext db) : IGateShiftRepository
{
    public Task<GateShift?> UnclosedOfAsync(Guid guardId, CancellationToken ct) =>
        db.GateShifts.SingleOrDefaultAsync(s => s.GuardUserId == guardId && s.ClosedAt == null, ct);

    public async Task<GateShiftRow?> UnclosedOnDeviceAsync(Guid complexId, string deviceId, Guid exceptGuardId, CancellationToken ct) =>
        await (from s in db.GateShifts.AsNoTracking()
               where s.ComplexId == complexId && s.DeviceId == deviceId && s.ClosedAt == null && s.GuardUserId != exceptGuardId
               join u in db.Users on s.GuardUserId equals u.Id
               select new GateShiftRow(s, u.FullName)).SingleOrDefaultAsync(ct);

    public async Task<GateShift> StartAsync(GateShift shift, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var open = await db.GateShifts
                .Where(s => s.ClosedAt == null && (s.GuardUserId == shift.GuardUserId || (s.ComplexId == shift.ComplexId && s.DeviceId == shift.DeviceId)))
                .ToListAsync(ct);
            foreach (var s in open) s.Close(ShiftClosure.UserChange, shift.OpenedAt);
            // Primero los cierres: los índices únicos no dejan dos sin cerrar del mismo vigilante ni del mismo equipo.
            await db.SaveChangesAsync(ct);
            db.GateShifts.Add(shift);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return shift;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Doble toque en «Empezar turno»: el otro llegó primero.
            db.ChangeTracker.Clear();
            if (await UnclosedOfAsync(shift.GuardUserId, ct) is { } winner) return winner;
            throw;
        }
    }

    public Task<GateShift?> GetAsync(Guid id, CancellationToken ct) => db.GateShifts.SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task CloseAllOfAsync(Guid guardId, ShiftClosure closure, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var s in await db.GateShifts.Where(s => s.GuardUserId == guardId && s.ClosedAt == null).ToListAsync(ct)) s.Close(closure, now);
        await db.SaveChangesAsync(ct);
    }

    public async Task<(IReadOnlyList<GateShiftRow> Rows, int Total)> ListAsync(Guid complexId, int page, int pageSize, CancellationToken ct)
    {
        var all = db.GateShifts.AsNoTracking().Where(s => s.ComplexId == complexId);
        var rows = await (from s in all
                          join u in db.Users on s.GuardUserId equals u.Id
                          orderby s.OpenedAt descending, s.Id descending
                          select new GateShiftRow(s, u.FullName)).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (rows, await all.CountAsync(ct));
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
