using Rexi.Application.Common;
using Rexi.Domain.Notifications;

namespace Rexi.Application.Notifications;

// Centro de notificaciones (openspec/changes/centro-notificaciones). Los módulos emiten un evento y el servicio decide canales según las preferencias.

/// <summary>
/// Lo que un módulo avisa. <c>Key</c> identifica el hecho (por ejemplo «parcel-arrived:{id}»): con el usuario y el canal impide duplicados.
/// El texto no lleva montos de mora ni datos de terceros.
/// </summary>
public sealed record NotificationEvent(string Key, NotificationType Type, Guid? ComplexId, IReadOnlyCollection<Guid> UserIds, string Title, string Body, string? Link);

public interface INotificationService
{
    Task PublishAsync(NotificationEvent e, CancellationToken ct);
}

/// <summary>Canal externo (correo, push). *Dato pendiente:* ninguno tiene proveedor todavía, así que no hay implementaciones registradas.</summary>
public interface IExternalNotificationChannel
{
    NotificationChannel Channel { get; }

    /// <summary>Envía; si falla, lanza la excepción y el servicio deja el intento como fallido.</summary>
    Task SendAsync(Guid userId, string title, string body, string? link, CancellationToken ct);
}

public interface INotificationRepository
{
    /// <summary>Canales ya entregados para el evento, por usuario (idempotencia).</summary>
    Task<HashSet<(Guid UserId, NotificationChannel Channel)>> DeliveredAsync(string eventKey, IReadOnlyCollection<Guid> userIds, CancellationToken ct);

    Task<IReadOnlyList<NotificationPreference>> PreferencesAsync(IReadOnlyCollection<Guid> userIds, NotificationType? type, CancellationToken ct);
    Task<IReadOnlyList<NotificationPreference>> PreferencesOfAsync(Guid userId, CancellationToken ct);

    void Add(Notification notification);
    void Add(NotificationDelivery delivery);
    void Add(NotificationPreference preference);

    Task<(IReadOnlyList<Notification> Rows, int Total)> ListAsync(Guid userId, int page, int pageSize, CancellationToken ct);
    Task<int> UnreadAsync(Guid userId, CancellationToken ct);
    Task<Notification?> GetAsync(Guid id, CancellationToken ct);
    Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record NotificationDto(Guid Id, NotificationType Type, string Title, string Body, string? Link, DateTimeOffset CreatedAt, bool Read);

public sealed record NotificationPageDto(IReadOnlyList<NotificationDto> Items, int Total, int Unread, int Page, int PageSize);

/// <summary>Un tipo de aviso y por qué canales lo recibe la persona. Los críticos no se apagan dentro de la app.</summary>
public sealed record PreferenceRowDto(NotificationType Type, bool Critical, bool InApp, bool Email, bool Push);

public static class NotificationErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta notificación no existe. Actualiza la lista.");
}
