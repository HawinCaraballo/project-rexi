using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Parcels;
using Rexi.Domain.Parcels;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Parcels;

public sealed class ParcelRepository(RexiDbContext db) : IParcelRepository
{
    private IQueryable<Parcel> Pending => db.Parcels.Where(p => p.DeliveryId == null);

    public async Task<IReadOnlyList<Parcel>> PendingAsync(Guid complexId, CancellationToken ct) =>
        await Pending.Where(p => p.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<Parcel>> PendingOfUnitAsync(Guid unitId, CancellationToken ct) =>
        await Pending.Where(p => p.UnitId == unitId).OrderBy(p => p.ArrivedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Parcel>> DeliveredAsync(Guid complexId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        await db.Parcels.Include(p => p.Delivery)
            .Where(p => p.ComplexId == complexId && p.Delivery != null && p.Delivery.UndoneAt == null && p.Delivery.At >= from && p.Delivery.At < to)
            .ToListAsync(ct);

    public Task<Parcel?> GetAsync(Guid id, CancellationToken ct) => db.Parcels.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<ParcelDelivery?> GetDeliveryAsync(Guid id, CancellationToken ct) => db.ParcelDeliveries.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Parcel>> OfDeliveryAsync(Guid deliveryId, CancellationToken ct) =>
        await db.Parcels.Where(p => p.DeliveryId == deliveryId).ToListAsync(ct);

    /// <summary>Incluye el código recién creado en esta misma operación (aún sin guardar).</summary>
    public async Task<ParcelPickupCode?> GetCodeAsync(Guid unitId, CancellationToken ct) =>
        db.ParcelPickupCodes.Local.FirstOrDefault(c => c.UnitId == unitId) ?? await db.ParcelPickupCodes.FirstOrDefaultAsync(c => c.UnitId == unitId, ct);

    public async Task<IReadOnlyList<Parcel>> DueForReminderAsync(DateTimeOffset arrivedBefore, CancellationToken ct) =>
        await Pending.Where(p => p.UnitId != null && p.ReminderSentAt == null && p.ArrivedAt <= arrivedBefore).ToListAsync(ct);

    public Task<int> CountPendingAsync(Guid complexId, CancellationToken ct) => Pending.CountAsync(p => p.ComplexId == complexId, ct);

    public void Add(Parcel parcel) => db.Parcels.Add(parcel);
    public void Add(ParcelDelivery delivery) => db.ParcelDeliveries.Add(delivery);
    public void Add(ParcelPickupCode code) => db.ParcelPickupCodes.Add(code);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Alguien más registró esto al mismo tiempo. Actualiza la lista.");
        }
    }
}

/// <summary>Aviso de desarrollo: deja constancia en el log, sin el código de retiro. *Dato pendiente:* app y correo.</summary>
public sealed class LogParcelNotifier(ILogger<LogParcelNotifier> logger) : IParcelNotifier
{
    public Task ArrivedAsync(Parcel parcel, string unit, CancellationToken ct)
    {
        logger.LogInformation("Aviso a {Unit}: llegó una encomienda ({Kind}); el residente ve su código de retiro en la app", unit, parcel.Kind);
        return Task.CompletedTask;
    }

    public Task DeliveredAsync(ParcelDelivery delivery, string unit, int count, CancellationToken ct)
    {
        logger.LogInformation("Aviso a {Unit}: {Count} encomienda(s) entregada(s) ({Method})", unit, count, delivery.Method);
        return Task.CompletedTask;
    }

    public Task ReminderAsync(Parcel parcel, CancellationToken ct)
    {
        logger.LogInformation("Recordatorio a la unidad {UnitId}: encomienda en portería desde {ArrivedAt}", parcel.UnitId, parcel.ArrivedAt);
        return Task.CompletedTask;
    }
}

/// <summary>Revisa cada hora las encomiendas con 3 días sin recoger (CU-1.07.07). *Supuesto:* una sola instancia de la API.</summary>
public sealed class ParcelRemindersWorker(IServiceScopeFactory scopes, ILogger<ParcelRemindersWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SendParcelRemindersCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló el envío de recordatorios de encomiendas");
            }
        }
    }
}
