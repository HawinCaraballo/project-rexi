using Microsoft.Extensions.Logging;
using Rexi.Application.Common.Exceptions;
using Rexi.Domain.Notifications;

namespace Rexi.Application.Notifications;

/// <summary>
/// Servicio único de notificaciones. La app siempre está disponible y se entrega aquí mismo. Correo y push quedan pendientes y los envía
/// <see cref="DeliverPendingNotificationsCommand"/> con reintentos, solo si hay un canal configurado; si no, queda en el log.
/// El evento no se duplica: la llave (evento, usuario, canal) es única.
/// </summary>
public sealed class NotificationService(
    INotificationRepository repo, IEnumerable<IExternalNotificationChannel> channels, IDeliveryTrigger trigger, ILogger<NotificationService> logger, TimeProvider clock) : INotificationService
{
    private static readonly NotificationChannel[] External = [NotificationChannel.Email, NotificationChannel.Push];

    public async Task PublishAsync(NotificationEvent e, CancellationToken ct)
    {
        var users = e.UserIds.Distinct().ToList();
        if (users.Count == 0)
        {
            logger.LogInformation("Notificación {Key} ({Type}): sin destinatarios, no se crea ninguna", e.Key, e.Type);
            return;
        }
        var done = await repo.DeliveredAsync(e.Key, users, ct);
        var prefs = (await repo.PreferencesAsync(users, e.Type, ct)).ToDictionary(p => (p.UserId, p.Channel), p => p.Enabled);
        var critical = NotificationRules.IsCritical(e.Type);
        var now = clock.GetUtcNow();
        var active = channels.Select(c => c.Channel).ToHashSet();
        var pending = false;

        foreach (var user in users)
        {
            bool On(NotificationChannel c) => (c == NotificationChannel.InApp && critical) || prefs.GetValueOrDefault((user, c), true);

            if (On(NotificationChannel.InApp) && !done.Contains((user, NotificationChannel.InApp)))
            {
                repo.Add(new Notification { UserId = user, ComplexId = e.ComplexId, Type = e.Type, Title = e.Title, Body = e.Body, Link = e.Link, EventKey = e.Key, CreatedAt = now });
                repo.Add(new NotificationDelivery { EventKey = e.Key, UserId = user, Channel = NotificationChannel.InApp, Status = DeliveryStatus.Sent, Attempts = 1, At = now });
            }
            foreach (var channel in External.Where(c => On(c) && !done.Contains((user, c))))
            {
                if (active.Contains(channel))
                {
                    repo.Add(new NotificationDelivery
                    {
                        EventKey = e.Key, UserId = user, Channel = channel, Status = DeliveryStatus.Pending, At = now, NextAttemptAt = now, Title = e.Title, Body = e.Body, Link = e.Link,
                    });
                    pending = true;
                    continue;
                }
                logger.LogInformation("Notificación {Key}: el canal {Channel} no tiene proveedor configurado; no se envía a {User}", e.Key, channel, user);
                repo.Add(new NotificationDelivery { EventKey = e.Key, UserId = user, Channel = channel, Status = DeliveryStatus.Skipped, At = now });
            }
        }

        try
        {
            await repo.SaveChangesAsync(ct);
        }
        catch (ConflictException)
        {
            // Otro proceso entregó el mismo evento al mismo tiempo: la llave única evitó el duplicado.
            logger.LogInformation("Notificación {Key}: ya la estaba entregando otro proceso", e.Key);
            return;
        }
        if (pending) trigger.Deliver();
    }
}
