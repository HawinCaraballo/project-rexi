using Rexi.Domain.Common;

namespace Rexi.Domain.Finance;

/// <summary>Estado de un pago (E02 › CU-1.02.07 a .10). Solo el aplicado cambia el saldo.</summary>
public enum PaymentStatus
{
    /// <summary>Comprobante del residente esperando a la administradora. Suspende los bloqueos por mora.</summary>
    InValidation,
    Applied,
    Rejected,
    Voided,
}

/// <summary>De dónde viene el pago: comprobante del residente, registro directo de la administradora (CU-1.02.09) o pago en línea.</summary>
public enum PaymentOrigin
{
    ResidentReceipt,
    Direct,
    /// <summary>Lo confirmó la pasarela (openspec/changes/pago-en-linea-pse).</summary>
    Gateway,
}

/// <summary>Medio del pago (CU-1.02.09). El comprobante del residente aún no lo pide (*Dato pendiente*).</summary>
public enum PaymentMethod
{
    Consignment,
    Transfer,
    Cash,
}

/// <summary>
/// Pago de una unidad. Se reparte de la cuota más antigua a la más reciente entre las cuotas que paga.
/// Queda a nombre de quien lo reportó (el arrendatario puede reportarlo, CU-1.02.07-06).
/// </summary>
public sealed class Payment : AuditableEntity
{
    public Guid ComplexId { get; set; }
    public Guid UnitId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaidOn { get; set; }
    public PaymentOrigin Origin { get; set; }
    public PaymentStatus Status { get; set; }
    /// <summary>Cuotas que paga, de la más antigua a la más reciente.</summary>
    public List<Guid> FeeIds { get; set; } = [];
    public Guid ReportedByUserId { get; set; }
    public string ReportedByName { get; set; } = string.Empty;
    /// <summary>Llave del archivo del comprobante en el almacenamiento.</summary>
    public string? ReceiptKey { get; set; }
    public string? ReceiptFileName { get; set; }
    public string? ReceiptContentType { get; set; }
    /// <summary>Motivo del rechazo (CU-1.02.08); lo ve el residente.</summary>
    public string? RejectionReason { get; set; }
    public PaymentMethod? Method { get; set; }
    /// <summary>Referencia bancaria. Vacía se muestra «Sin referencia».</summary>
    public string? Reference { get; set; }
    /// <summary>«En espera de verificar en el banco»: sigue en validación y los bloqueos siguen suspendidos (CU-1.02.08-04).</summary>
    public bool OnHoldForBank { get; set; }
    /// <summary>Cuándo la administradora lo validó o rechazó; permite deshacer por un rato.</summary>
    public DateTimeOffset? ResolvedAt { get; set; }
    /// <summary>Motivo de la anulación (CU-1.02.10). El pago nunca se borra: queda en el historial.</summary>
    public string? VoidReason { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    /// <summary>Consecutivo del recibo en el conjunto (RC-0001), asignado la primera vez que el pago queda aplicado.</summary>
    public int? ReceiptNumber { get; set; }

    public string? ReceiptCode => ReceiptNumber is { } n ? $"RC-{n:0000}" : null;
}
