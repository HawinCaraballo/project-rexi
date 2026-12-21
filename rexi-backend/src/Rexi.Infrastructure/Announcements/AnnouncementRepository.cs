using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Announcements;
using Rexi.Domain.Announcements;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Announcements;

public sealed class AnnouncementRepository(RexiDbContext db) : IAnnouncementRepository
{
    public async Task<IReadOnlyList<Announcement>> ListAsync(Guid complexId, CancellationToken ct) =>
        await db.Announcements.Where(a => a.ComplexId == complexId).OrderByDescending(a => a.PublishAt).ToListAsync(ct);

    public Task<Announcement?> GetAsync(Guid id, CancellationToken ct) => db.Announcements.FirstOrDefaultAsync(a => a.Id == id, ct);

    public void Add(Announcement announcement) => db.Announcements.Add(announcement);

    public async Task<IReadOnlyList<Announcement>> DueAsync(DateTimeOffset now, CancellationToken ct) =>
        await db.Announcements.Where(a => a.Status == AnnouncementStatus.Scheduled && a.PublishAt <= now).ToListAsync(ct);

    public async Task<ILookup<Guid, Guid>> ReadersAsync(IReadOnlyCollection<Guid> announcementIds, CancellationToken ct) =>
        (await db.AnnouncementReads.Where(r => announcementIds.Contains(r.AnnouncementId)).Select(r => new { r.AnnouncementId, r.UserId }).ToListAsync(ct))
        .ToLookup(r => r.AnnouncementId, r => r.UserId);

    public Task<bool> WasReadAsync(Guid announcementId, Guid userId, CancellationToken ct) =>
        db.AnnouncementReads.AnyAsync(r => r.AnnouncementId == announcementId && r.UserId == userId, ct);

    public void Add(AnnouncementRead read) => db.AnnouncementReads.Add(read);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

/// <summary>*Dato pendiente*: la notificación en la app y por correo. Por ahora queda en el log.</summary>
public sealed class LogAnnouncementNotifier(ILogger<LogAnnouncementNotifier> logger) : IAnnouncementNotifier
{
    public Task PublishedAsync(Announcement announcement, IReadOnlyCollection<Guid> recipients, CancellationToken ct)
    {
        logger.LogInformation("Comunicado {Id} publicado: aviso a {Recipients} residentes con cuenta activa", announcement.Id, recipients.Count);
        return Task.CompletedTask;
    }
}

/// <summary>Publica cada minuto los comunicados programados cuya hora llegó (CU-1.08.01).</summary>
public sealed class ScheduledAnnouncementsWorker(IServiceScopeFactory scopes, ILogger<ScheduledAnnouncementsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new PublishDueAnnouncementsCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la publicación de comunicados programados");
            }
        }
    }
}
