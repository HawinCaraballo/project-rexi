using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Domain.Notifications;

namespace Rexi.Application.Notifications;

/// <summary>
/// Envía por correo y push lo que está pendiente (openspec/changes/centro-notificaciones, 4.1). Lo llama Hangfire al publicar y cada minuto.
/// Si un canal falla, el envío queda para más tarde con espera creciente; la notificación en la app no se toca.
/// </summary>
public sealed record DeliverPendingNotificationsCommand : IRequest<int>;

public sealed class DeliverPendingNotificationsHandler(
    INotificationRepository repo, IEnumerable<IExternalNotificationChannel> channels, ILogger<DeliverPendingNotificationsHandler> logger, TimeProvider clock)
    : IRequestHandler<DeliverPendingNotificationsCommand, int>
{
    /// <summary>20 envíos de hasta 20 segundos cada uno caben en el plazo.</summary>
    private const int Batch = 20;
    /// <summary>Mientras un proceso envía, otro no toma el mismo envío. Si el proceso muere, se retoma al vencer.</summary>
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);

    public async Task<int> Handle(DeliverPendingNotificationsCommand r, CancellationToken ct)
    {
        var sent = 0;
        while (true)
        {
            var batch = await repo.ClaimPendingAsync(Batch, clock.GetUtcNow(), Lease, ct);
            foreach (var d in batch)
            {
                if (await SendAsync(d, ct)) sent++;
                await repo.SaveChangesAsync(ct);
            }
            if (batch.Count < Batch) return sent;
        }
    }

    private async Task<bool> SendAsync(NotificationDelivery d, CancellationToken ct)
    {
        var channel = channels.FirstOrDefault(c => c.Channel == d.Channel);
        if (channel is null)
        {
            // Quitaron el proveedor con envíos en cola.
            logger.LogInformation("Notificación {Key}: el canal {Channel} ya no tiene proveedor configurado", d.EventKey, d.Channel);
            d.Skip(clock.GetUtcNow());
            return false;
        }
        try
        {
            var result = await channel.SendAsync(d.UserId, d.Title ?? "", d.Body ?? "", d.Link, ct);
            if (result == ChannelResult.Sent)
            {
                d.Succeed(clock.GetUtcNow());
                return true;
            }
            d.Skip(clock.GetUtcNow());
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            d.Fail(ex.Message, permanent: ex is ChannelRejectedException, clock.GetUtcNow());
            logger.LogWarning(ex, "Notificación {Key}: falló el canal {Channel}, intento {Attempt} ({Status})", d.EventKey, d.Channel, d.Attempts, d.Status);
        }
        return false;
    }
}
