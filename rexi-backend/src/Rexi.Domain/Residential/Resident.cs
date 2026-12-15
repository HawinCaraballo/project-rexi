using Rexi.Domain.Common;

namespace Rexi.Domain.Residential;

/// <summary>Estado guardado de la cuenta. «Enlace vencido» se calcula con <see cref="Resident.InviteExpiresAt"/>.</summary>
public enum ResidentAccount
{
    Active,
    Invited,
    NoAccount,
    Retired,
}

/// <summary>Por qué alguien quedó sin cuenta: sin correo, o no aceptó la autorización de datos (F6, T6).</summary>
public enum NoAccountReason
{
    NoEmail,
    DeclinedConsent,
}

/// <summary>
/// Residente de una unidad en el directorio (E06, A3): una fila por persona y unidad, como en el prototipo.
/// Una persona con varias unidades tiene varias filas con el mismo documento y una sola cuenta.
/// </summary>
public sealed class Resident : AuditableEntity
{
    public Guid ComplexId { get; set; }
    public Guid UnitId { get; set; }
    public ResidentRelation Relation { get; set; }
    public string FullName { get; set; } = "";
    /// <summary>Con el tipo, como «CC 1234567890».</summary>
    public string Document { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public bool LivesInUnit { get; set; } = true;
    /// <summary>Cuenta de acceso, cuando ya la activó.</summary>
    public Guid? UserId { get; set; }

    public ResidentAccount Account { get; set; }
    /// <summary>Fecha del último cambio de la cuenta: envío de la invitación, alta sin cuenta, rechazo de la autorización o retiro.</summary>
    public DateTimeOffset AccountAt { get; set; }
    public NoAccountReason? NoAccountReason { get; set; }

    /// <summary>SHA-256 del enlace de invitación; el enlace en claro solo viaja en el correo.</summary>
    public string? InviteTokenHash { get; set; }
    public DateTimeOffset? InviteExpiresAt { get; set; }

    /// <summary>Cuándo aceptó la autorización de datos (Ley 1581) al activar: fecha y hora (CU-1.06.04-01).</summary>
    public DateTimeOffset? DataConsentAt { get; set; }

    /// <summary>Solo arrendatarios: inicio y fin del contrato (CU-1.06.08).</summary>
    public DateOnly? ContractStart { get; set; }
    public DateOnly? ContractEnd { get; set; }
    /// <summary>Fin del contrato que ya se avisó 7 días antes (CU-1.06.09): si se extiende, se vuelve a avisar.</summary>
    public DateOnly? ContractNoticeFor { get; set; }

    /// <summary>Llave del pedido que la creó: un reintento con la misma llave no la repite (E00, CU-1.00.08).</summary>
    public Guid? RequestId { get; set; }
}
