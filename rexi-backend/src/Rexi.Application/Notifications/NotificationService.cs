using Microsoft.Extensions.Logging;
using Rexi.Application.Common.Exceptions;
using Rexi.Domain.Notifications;

namespace Rexi.Application.Notifications;

/// <summary>
/// Servicio único de notificaciones. La app siempre está disponible; correo y push se entregan solo si hay un canal
/// configurado, y si no queda en el log. El evento no se duplica: la llave (evento, usuario, canal) es única.
/// </summary>
public sealed class NotificationService(
    INotificationRepository repo, IEnumerable<IExternalNotificationChannel> channels, ILogger<NotificationService> logger, TimeProvider clock) : INotificationService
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
        var external = new List<(Guid User, NotificationChannel Channel, NotificationDelivery Delivery)>();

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
                var delivery = new NotificationDelivery { EventKey = e.Key, UserId = user, Channel = channel, Status = DeliveryStatus.Skipped, At = now };
                repo.Add(delivery);
                external.Add((user, channel, delivery));
            }
        }

        foreach (var (user, channel, delivery) in external)
        {
            var adapter = channels.FirstOrDefault(c => c.Channel == channel);
            if (adapter is null)
            {
                // *Dato pendiente:* sin proveedor de correo o push, la app ya avisó y el envío externo queda en el log.
                logger.LogInformation("Notificación {Key}: el canal {Channel} no tiene proveedor configurado; no se envía a {User}", e.Key, channel, user);
                continue;
            }
            delivery.Attempts = 1;
            try
            {
                await adapter.SendAsync(user, e.Title, e.Body, e.Link, ct);
                delivery.Status = DeliveryStatus.Sent;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                delivery.Status = DeliveryStatus.Failed;
                delivery.Error = ex.Message.Length > 300 ? ex.Message[..300] : ex.Message;
                logger.LogWarning(ex, "Notificación {Key}: falló el canal {Channel} para {User}", e.Key, channel, user);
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
        }
    }
}
