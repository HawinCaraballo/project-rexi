using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Notifications;
using Rexi.Domain.Notifications;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Notifications;

public sealed class NotificationRepository(RexiDbContext db) : INotificationRepository
{
    public async Task<HashSet<(Guid UserId, NotificationChannel Channel)>> DeliveredAsync(string eventKey, IReadOnlyCollection<Guid> userIds, CancellationToken ct) =>
        (await db.NotificationDeliveries.AsNoTracking().Where(d => d.EventKey == eventKey && userIds.Contains(d.UserId)).Select(d => new { d.UserId, d.Channel }).ToListAsync(ct))
        .Select(d => (d.UserId, d.Channel)).ToHashSet();

    public async Task<IReadOnlyList<NotificationPreference>> PreferencesAsync(IReadOnlyCollection<Guid> userIds, NotificationType? type, CancellationToken ct) =>
        await db.NotificationPreferences.AsNoTracking().Where(p => userIds.Contains(p.UserId) && (type == null || p.Type == type)).ToListAsync(ct);

    public async Task<IReadOnlyList<NotificationPreference>> PreferencesOfAsync(Guid userId, CancellationToken ct) =>
        await db.NotificationPreferences.Where(p => p.UserId == userId).ToListAsync(ct);

    public void Add(Notification notification) => db.Notifications.Add(notification);
    public void Add(NotificationDelivery delivery) => db.NotificationDeliveries.Add(delivery);
    public void Add(NotificationPreference preference) => db.NotificationPreferences.Add(preference);

    public async Task<IReadOnlyList<NotificationDelivery>> ClaimPendingAsync(int max, DateTimeOffset now, TimeSpan lease, CancellationToken ct)
    {
        var (at, until) = (now.ToUniversalTime(), (now + lease).ToUniversalTime());
        return await db.NotificationDeliveries.FromSql($"""
            UPDATE notifications.notification_deliveries SET next_attempt_at = {until}
            WHERE id IN (
                SELECT id FROM notifications.notification_deliveries
                WHERE status = 'Pending' AND next_attempt_at <= {at}
                ORDER BY next_attempt_at LIMIT {max} FOR UPDATE SKIP LOCKED)
            RETURNING *
            """).ToListAsync(ct);
    }

    public Task<PushDevice?> DeviceAsync(string token, CancellationToken ct) => db.PushDevices.FirstOrDefaultAsync(d => d.Token == token, ct);
    public async Task<IReadOnlyList<PushDevice>> DevicesAsync(Guid userId, CancellationToken ct) => await db.PushDevices.Where(d => d.UserId == userId).ToListAsync(ct);
    public void Add(PushDevice device) => db.PushDevices.Add(device);
    public void Remove(PushDevice device) => db.PushDevices.Remove(device);

    public async Task<(IReadOnlyList<Notification> Rows, int Total)> ListAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        var q = db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        return (await q.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct), await q.CountAsync(ct));
    }

    public Task<int> UnreadAsync(Guid userId, CancellationToken ct) => db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);

    public Task<Notification?> GetAsync(Guid id, CancellationToken ct) => db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
        await db.Notifications.Where(n => n.UserId == userId && n.ReadAt == null).ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Este aviso ya se estaba entregando.");
        }
    }
}
