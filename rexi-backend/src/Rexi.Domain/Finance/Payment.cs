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

/// <summary>De dónde viene el pago: comprobante del residente o registro directo de la administradora (CU-1.02.09).</summary>
public enum PaymentOrigin
{
    ResidentReceipt,
    Direct,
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
}
