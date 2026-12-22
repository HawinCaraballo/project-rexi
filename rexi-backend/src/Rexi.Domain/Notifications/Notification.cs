using Rexi.Domain.Common;

namespace Rexi.Domain.Notifications;

// Centro de notificaciones (openspec/changes/centro-notificaciones). El canal «app» no depende de un proveedor; correo y push esperan la decisión.

public enum NotificationType
{
    ParcelArrived,
    ParcelDelivered,
    ParcelReminder,
    AnnouncementPublished,
    IncidentUrgent,
    IncidentAttended,
    PqrsReceived,
    PqrsUpdated,
    PqrsDueSoon,
    BookingRequested,
    BookingDecided,
    VisitOverdue,
    /// <summary>Cambios de acceso: arrendatarios, contratos y cambio de propietario.</summary>
    TenantAccess,
    FeeReceipt,
    FeeDueSoon,
    FeeOverdue,
    /// <summary>Crítico: bloqueo por mora. Siempre llega dentro de la app.</summary>
    ArrearsBlock,
    /// <summary>Crítico: seguridad de la cuenta. Siempre llega dentro de la app.</summary>
    AccountSecurity,
}

public enum NotificationChannel
{
    InApp,
    Email,
    Push,
}

public enum DeliveryStatus
{
    Sent,
    /// <summary>El canal no tiene proveedor configurado: queda en el log.</summary>
    Skipped,
    Failed,
}

public static class NotificationRules
{
    /// <summary>Seguridad de la cuenta y bloqueos por mora no se pueden apagar en la app.</summary>
    public static bool IsCritical(NotificationType type) => type is NotificationType.ArrearsBlock or NotificationType.AccountSecurity;
}

/// <summary>Una notificación en la bandeja de una persona. Su texto no lleva montos de mora ni datos de terceros.</summary>
public sealed class Notification : BaseEntity
{
    public Guid UserId { get; init; }
    public Guid? ComplexId { get; init; }
    public NotificationType Type { get; init; }
    public required string Title { get; init; }
    public required string Body { get; init; }
    /// <summary>Ruta de la app a la que lleva al abrirla.</summary>
    public string? Link { get; init; }
    /// <summary>Identifica el hecho que avisa (por ejemplo «parcel-arrived:{id}»): con el usuario, impide duplicados.</summary>
    public required string EventKey { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; private set; }

    public bool Read => ReadAt is not null;

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}

/// <summary>Si una persona recibe un tipo de aviso por un canal. Sin fila, el canal está activo.</summary>
public sealed class NotificationPreference : BaseEntity
{
    public Guid UserId { get; init; }
    public NotificationType Type { get; init; }
    public NotificationChannel Channel { get; init; }
    public bool Enabled { get; set; }
}

/// <summary>Un envío por un canal para una persona. La llave (evento, usuario, canal) es única: reintentar no duplica.</summary>
public sealed class NotificationDelivery : BaseEntity
{
    public required string EventKey { get; init; }
    public Guid UserId { get; init; }
    public NotificationChannel Channel { get; init; }
    public DeliveryStatus Status { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset At { get; set; }
}
