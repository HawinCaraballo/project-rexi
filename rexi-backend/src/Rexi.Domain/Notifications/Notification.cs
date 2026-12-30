using Rexi.Domain.Common;
using Rexi.Domain.Enums;

namespace Rexi.Domain.Notifications;

// Centro de notificaciones (openspec/changes/centro-notificaciones). El canal «app» no depende de un proveedor; correo y push se activan por configuración.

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
    /// <summary>A la administración: hay un vehículo por aprobar.</summary>
    VehicleSubmitted,
    /// <summary>Al residente: aprobaron, rechazaron o dieron de baja su vehículo.</summary>
    VehicleReviewed,
    VisitArrived,
    /// <summary>A la administración: entró un vehículo sin aprobar o hubo una entrada por urgencia.</summary>
    GateAlert,
    PaymentUpdated,
    /// <summary>A la administración: multa por aprobar o apelación por resolver.</summary>
    FineReceived,
    FineUpdated,
    Survey,
    /// <summary>A la administración: solicitud nueva o tarea preventiva próxima.</summary>
    MaintenanceReceived,
    MaintenanceResolved,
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
    /// <summary>El canal no tiene proveedor configurado, o la persona no tiene a dónde enviarle por ahí.</summary>
    Skipped,
    /// <summary>Se rechazó o se agotaron los intentos.</summary>
    Failed,
    /// <summary>Espera su envío o su siguiente intento.</summary>
    Pending,
}

public static class NotificationRules
{
    /// <summary>Seguridad de la cuenta y bloqueos por mora no se pueden apagar en la app.</summary>
    public static bool IsCritical(NotificationType type) => type is NotificationType.ArrearsBlock or NotificationType.AccountSecurity;

    /// <summary>Si ese tipo de aviso le puede llegar a un rol: las preferencias solo ofrecen los suyos.</summary>
    public static bool Reaches(NotificationType type, string? role) => type switch
    {
        NotificationType.AccountSecurity => true,
        // Le llega a quien reportó la novedad: residente o portería.
        NotificationType.IncidentAttended => role is Roles.Owner or Roles.Tenant or Roles.Guard,
        NotificationType.TenantAccess => role is not Roles.Guard,
        NotificationType.IncidentUrgent or NotificationType.PqrsReceived or NotificationType.PqrsDueSoon or NotificationType.BookingRequested
            or NotificationType.VehicleSubmitted or NotificationType.GateAlert or NotificationType.FineReceived or NotificationType.MaintenanceReceived =>
            role is Roles.Admin or Roles.SuperAdmin,
        _ => role is Roles.Owner or Roles.Tenant,
    };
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

    /// <summary>Lo que se va a enviar. Solo mientras está pendiente: al terminar se borra.</summary>
    public string? Title { get; set; }
    public string? Body { get; set; }
    public string? Link { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }

    /// <summary>Espera antes de cada nuevo intento: cinco intentos en unas dos horas y media (*Supuesto*).</summary>
    private static readonly TimeSpan[] Waits = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2)];

    public void Succeed(DateTimeOffset now)
    {
        Attempts++;
        Close(DeliveryStatus.Sent, null, now);
    }

    public void Skip(DateTimeOffset now) => Close(DeliveryStatus.Skipped, null, now);

    /// <summary>Programa el siguiente intento, o lo da por fallido si ya no tiene caso insistir.</summary>
    public void Fail(string error, bool permanent, DateTimeOffset now)
    {
        Attempts++;
        var message = error.Length > 300 ? error[..300] : error;
        if (permanent || Attempts > Waits.Length)
        {
            Close(DeliveryStatus.Failed, message, now);
            return;
        }
        Error = message;
        At = now;
        NextAttemptAt = now + Waits[Attempts - 1];
    }

    private void Close(DeliveryStatus status, string? error, DateTimeOffset now)
    {
        Status = status;
        Error = error;
        At = now;
        NextAttemptAt = null;
        Title = Body = Link = null;
    }
}

/// <summary>Dispositivo donde la persona aceptó avisos push. El token lo da el proveedor y es único por dispositivo.</summary>
public sealed class PushDevice : BaseEntity
{
    public const int MaxToken = 512;

    public Guid UserId { get; set; }
    public required string Token { get; init; }
    public DateTimeOffset SeenAt { get; set; }
}
