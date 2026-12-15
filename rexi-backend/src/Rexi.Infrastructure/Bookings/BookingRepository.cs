using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Rexi.Application.Bookings;
using Rexi.Application.Common.Exceptions;
using Rexi.Domain.Bookings;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Bookings;

public sealed class BookingRepository(RexiDbContext db) : IBookingRepository
{
    private static readonly BookingStatus[] ActiveStatuses = [BookingStatus.Confirmed, BookingStatus.Pending];

    public async Task<IReadOnlyList<BookingZone>> ZonesAsync(Guid complexId, CancellationToken ct) =>
        await db.BookingZones.Where(z => z.ComplexId == complexId).ToListAsync(ct);

    public Task<BookingZone?> GetZoneAsync(Guid id, CancellationToken ct) => db.BookingZones.FirstOrDefaultAsync(z => z.Id == id, ct);

    public void Add(BookingZone zone) => db.BookingZones.Add(zone);

    public async Task<IReadOnlyList<ZoneClosure>> ClosuresAsync(Guid complexId, Guid? zoneId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await db.ZoneClosures
            .Where(c => c.ComplexId == complexId && c.RemovedAt == null && c.From <= to && c.To >= from && (zoneId == null || c.ZoneId == zoneId))
            .ToListAsync(ct);

    public Task<ZoneClosure?> GetClosureAsync(Guid id, CancellationToken ct) => db.ZoneClosures.FirstOrDefaultAsync(c => c.Id == id, ct);

    public void Add(ZoneClosure closure) => db.ZoneClosures.Add(closure);

    public async Task<IReadOnlyList<Booking>> ActiveAsync(Guid zoneId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await db.Bookings.Where(b => b.ZoneId == zoneId && ActiveStatuses.Contains(b.Status) && b.Date >= from && b.Date <= to).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> OfUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Bookings.Where(b => b.UnitId == unitId).OrderBy(b => b.Date).ThenBy(b => b.Hour).ToListAsync(ct);

    public Task<Booking?> GetAsync(Guid id, CancellationToken ct) => db.Bookings.FirstOrDefaultAsync(b => b.Id == id, ct);

    public void Add(Booking booking) => db.Bookings.Add(booking);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException(BookingErrors.Taken);
        }
    }
}

/// <summary>*Dato pendiente*: app y correo. Por ahora los avisos solo quedan en el log, sin datos personales.</summary>
public sealed class LogBookingNotifier(ILogger<LogBookingNotifier> logger) : IBookingNotifier
{
    public Task RequestedAsync(Booking booking, string zone, CancellationToken ct)
    {
        logger.LogInformation("Aviso a la administración: reserva {Id} de {Zone} por aprobar ({Date} {Hour}:00)", booking.Id, zone, booking.Date, booking.Hour);
        return Task.CompletedTask;
    }

    public Task CancelledByClosureAsync(Booking booking, string zone, string reason, CancellationToken ct)
    {
        logger.LogInformation("Aviso al residente: reserva {Id} de {Zone} cancelada por bloqueo de fechas ({Reason})", booking.Id, zone, reason);
        return Task.CompletedTask;
    }
}
