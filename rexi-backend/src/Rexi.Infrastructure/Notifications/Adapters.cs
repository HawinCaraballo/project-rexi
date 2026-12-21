using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Rexi.Application.Announcements;
using Rexi.Application.Notifications;
using Rexi.Application.Parcels;
using Rexi.Domain.Announcements;
using Rexi.Domain.Notifications;
using Rexi.Domain.Parcels;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Notifications;

// Reemplazan a los Log*Notifier: cada módulo conserva su interfaz y el servicio único decide los canales. Los textos no llevan datos de terceros.

/// <summary>Quienes reciben por una unidad: personas con cuenta activa en ella.</summary>
internal static class UnitRecipients
{
    public static async Task<IReadOnlyCollection<Guid>> OfAsync(RexiDbContext db, Guid unitId, CancellationToken ct) =>
        await db.Residents.AsNoTracking()
            .Where(r => r.UnitId == unitId && r.Account == ResidentAccount.Active && r.UserId != null)
            .Select(r => r.UserId!.Value).Distinct().ToListAsync(ct);
}

public sealed class ParcelNotificationAdapter(INotificationService notifications, RexiDbContext db, ILogger<ParcelNotificationAdapter> logger) : IParcelNotifier
{
    private const string Link = "/residente/inicio";

    public async Task ArrivedAsync(Parcel parcel, string unit, CancellationToken ct)
    {
        logger.LogInformation("Aviso a {Unit}: llegó una encomienda ({Kind}); el residente ve su código de retiro en la app", unit, parcel.Kind);
        if (parcel.UnitId is not { } unitId) return;
        await notifications.PublishAsync(new NotificationEvent(
            $"parcel-arrived:{parcel.Id}", NotificationType.ParcelArrived, parcel.ComplexId, await UnitRecipients.OfAsync(db, unitId, ct),
            "Llegó una encomienda", "Hay una encomienda para tu unidad en portería. Tu código de retiro está en la app.", Link), ct);
    }

    public async Task DeliveredAsync(ParcelDelivery delivery, string unit, int count, CancellationToken ct)
    {
        logger.LogInformation("Aviso a {Unit}: {Count} encomienda(s) entregada(s) ({Method})", unit, count, delivery.Method);
        await notifications.PublishAsync(new NotificationEvent(
            $"parcel-delivered:{delivery.Id}", NotificationType.ParcelDelivered, delivery.ComplexId, await UnitRecipients.OfAsync(db, delivery.UnitId, ct),
            count == 1 ? "Entregamos tu encomienda" : "Entregamos tus encomiendas", count == 1 ? "Portería entregó una encomienda de tu unidad." : $"Portería entregó {count} encomiendas de tu unidad.", Link), ct);
    }

    public async Task ReminderAsync(Parcel parcel, CancellationToken ct)
    {
        logger.LogInformation("Recordatorio a la unidad {UnitId}: encomienda en portería desde {ArrivedAt}", parcel.UnitId, parcel.ArrivedAt);
        if (parcel.UnitId is not { } unitId) return;
        await notifications.PublishAsync(new NotificationEvent(
            $"parcel-reminder:{parcel.Id}", NotificationType.ParcelReminder, parcel.ComplexId, await UnitRecipients.OfAsync(db, unitId, ct),
            "Tu encomienda sigue en portería", "Tienes una encomienda sin recoger hace varios días. Pasa por ella con tu código de retiro.", Link), ct);
    }
}

public sealed class AnnouncementNotificationAdapter(INotificationService notifications, ILogger<AnnouncementNotificationAdapter> logger) : IAnnouncementNotifier
{
    public async Task PublishedAsync(Announcement announcement, IReadOnlyCollection<Guid> recipients, CancellationToken ct)
    {
        logger.LogInformation("Comunicado {Id} publicado: aviso a {Recipients} residentes con cuenta activa", announcement.Id, recipients.Count);
        await notifications.PublishAsync(new NotificationEvent(
            $"announcement:{announcement.Id}", NotificationType.AnnouncementPublished, announcement.ComplexId, recipients,
            "Nuevo comunicado", announcement.Title.Length > 200 ? announcement.Title[..200] : announcement.Title, "/residente/comunicados"), ct);
    }
}
