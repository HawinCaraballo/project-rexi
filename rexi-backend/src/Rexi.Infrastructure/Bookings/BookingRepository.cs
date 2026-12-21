using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

    public async Task<IReadOnlyList<Booking>> UnbilledWithFeeAsync(Guid complexId, CancellationToken ct) =>
        await db.Bookings.Where(b => b.ComplexId == complexId && b.Status == BookingStatus.Confirmed && b.FeeAmount > 0 && b.FeeId == null).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> OfFeesAsync(IEnumerable<Guid> feeIds, CancellationToken ct)
    {
        var ids = feeIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.Bookings.Where(b => b.FeeId != null && ids.Contains(b.FeeId.Value)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ZoneFeeLine>> FeeLinesAsync(IEnumerable<Guid> feeIds, CancellationToken ct)
    {
        var ids = feeIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        return await (from b in db.Bookings.AsNoTracking()
                      join z in db.BookingZones.AsNoTracking() on b.ZoneId equals z.Id
                      where b.FeeId != null && ids.Contains(b.FeeId.Value)
                      select new ZoneFeeLine(b.FeeId!.Value, z.Name, b.Date, b.FeeAmount)).ToListAsync(ct);
    }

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

    public async Task<IReadOnlyList<Booking>> PendingAsync(Guid complexId, DateOnly from, CancellationToken ct) =>
        await db.Bookings.Where(b => b.ComplexId == complexId && b.Status == BookingStatus.Pending && b.Date >= from).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> ActiveInComplexAsync(Guid complexId, Guid? zoneId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await db.Bookings
            .Where(b => b.ComplexId == complexId && (zoneId == null || b.ZoneId == zoneId) && ActiveStatuses.Contains(b.Status) && b.Date >= from && b.Date <= to)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> PendingUntilAsync(DateOnly to, CancellationToken ct) =>
        await db.Bookings.Where(b => b.Status == BookingStatus.Pending && b.Date <= to).ToListAsync(ct);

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
    public Task DecidedAsync(Booking booking, string zone, CancellationToken ct)
    {
        logger.LogInformation("Aviso al residente: reserva {Id} de {Zone} quedó {Status} ({Reason})", booking.Id, zone, booking.Status, booking.Reason);
        return Task.CompletedTask;
    }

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

/// <summary>CU-1.07.11: cada 5 minutos cancela las pendientes que nadie respondió y empiezan en 24 horas o menos.</summary>
public sealed class UnansweredBookingsWorker(IServiceScopeFactory scopes, ILogger<UnansweredBookingsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CancelUnansweredBookingsCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la cancelación automática de reservas sin respuesta");
            }
        }
    }
}
