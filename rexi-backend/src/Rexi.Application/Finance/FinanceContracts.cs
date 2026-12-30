using Rexi.Application.Common;
using Rexi.Domain.Finance;

namespace Rexi.Application.Finance;

/// <summary>Avisos de pagos a la unidad (E02). Los textos no llevan montos.</summary>
public interface IPaymentNotifier
{
    /// <summary>El pago quedó aplicado: comprobante validado, pago directo o en línea.</summary>
    Task AppliedAsync(Payment payment, CancellationToken ct);
    /// <summary>El comprobante no se aceptó, con el motivo.</summary>
    Task RejectedAsync(Payment payment, CancellationToken ct);
    /// <summary>El pago se anuló, con el motivo. <c>backToArrears</c>: la unidad volvió a quedar en mora.</summary>
    Task VoidedAsync(Payment payment, bool backToArrears, CancellationToken ct);
    /// <summary>La administración reenvió el recibo del pago.</summary>
    Task ReceiptResentAsync(Payment payment, CancellationToken ct);
}

public interface IFinanceRepository
{
    /// <summary>Cuotas del mes que cuentan (borrador o enviadas); con <paramref name="includeVoided"/>, también las anuladas.</summary>
    Task<IReadOnlyList<Fee>> GetFeesAsync(Guid complexId, string period, bool includeVoided, CancellationToken ct);
    void AddFees(IEnumerable<Fee> fees);
    /// <summary>Cuotas enviadas de una unidad (las que ve el residente), de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<Fee>> GetSentFeesForUnitAsync(Guid unitId, CancellationToken ct);
    void AddPayment(Payment payment);
    /// <summary>Siguiente consecutivo de recibo del conjunto.</summary>
    Task<int> NextReceiptNumberAsync(Guid complexId, CancellationToken ct);
    /// <summary>Todos los pagos de una unidad, también los anulados (historial del estado de cuenta).</summary>
    Task<IReadOnlyList<Payment>> GetAllPaymentsForUnitAsync(Guid unitId, CancellationToken ct);
    /// <summary>Comprobantes en validación del conjunto, del más antiguo al más reciente.</summary>
    Task<IReadOnlyList<Payment>> GetPaymentsInValidationAsync(Guid complexId, CancellationToken ct);
    Task<Payment?> GetPaymentAsync(Guid complexId, Guid paymentId, CancellationToken ct);
    /// <summary>Referencias de los pagos aplicados del conjunto (aviso de referencia repetida).</summary>
    Task<HashSet<string>> GetAppliedReferencesAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Fee>> GetFeesByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct);
    void AddExtraordinaryCharge(ExtraordinaryCharge charge, IEnumerable<ExtraordinaryChargeShare> shares);
    void AddExtraordinaryShares(IEnumerable<ExtraordinaryChargeShare> shares);
    void RemoveExtraordinaryShares(IEnumerable<ExtraordinaryChargeShare> shares);
    Task<IReadOnlyList<ExtraordinaryCharge>> GetExtraordinaryChargesAsync(Guid complexId, CancellationToken ct);
    Task<ExtraordinaryCharge?> GetExtraordinaryChargeAsync(Guid complexId, Guid id, CancellationToken ct);
    Task<IReadOnlyList<ExtraordinaryChargeShare>> GetSharesOfChargesAsync(IEnumerable<Guid> chargeIds, CancellationToken ct);
    /// <summary>Partes activas del mes que ninguna cuota ha tomado, con el nombre de su extraordinaria.</summary>
    Task<IReadOnlyList<(ExtraordinaryChargeShare Share, string ChargeName)>> GetPendingSharesAsync(Guid complexId, FeePeriod period, CancellationToken ct);
    /// <summary>Partes que ya están en alguna de esas cuotas, con el nombre de su extraordinaria.</summary>
    Task<IReadOnlyList<(ExtraordinaryChargeShare Share, string ChargeName)>> GetSharesByFeeIdsAsync(IEnumerable<Guid> feeIds, CancellationToken ct);
    /// <summary>Versiones de la configuración de interés de mora, de la más antigua a la vigente.</summary>
    Task<IReadOnlyList<LateInterestSetting>> GetLateInterestSettingsAsync(Guid complexId, CancellationToken ct);
    void AddLateInterestSetting(LateInterestSetting setting);
    /// <summary>Interés ya cobrado del conjunto o de una sola unidad.</summary>
    Task<IReadOnlyList<LateInterestLine>> GetLateInterestLinesAsync(Guid complexId, Guid? unitId, CancellationToken ct);
    void AddLateInterestLines(IEnumerable<LateInterestLine> lines);
    /// <summary>Al anular un borrador, los días que cobraba quedan libres para la cuota que se regenere.</summary>
    Task ReleaseLateInterestAsync(IEnumerable<Guid> feeIds, CancellationToken ct);
    Task<IReadOnlyList<Fee>> GetSentFeesForComplexAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Payment>> GetPaymentsForComplexAsync(Guid complexId, CancellationToken ct);
    Task<HashSet<(Guid FeeId, PaymentReminderKind Kind)>> GetRemindersAsync(IReadOnlyCollection<Guid> feeIds, CancellationToken ct);
    void AddReminder(PaymentReminder reminder);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Qué falta para generar cuotas. <c>Fix</c> dice dónde se corrige: estructura, datos-del-conjunto o importar.</summary>
public sealed record FeeRequirementDto(string Code, string Message, string Fix);

public sealed record FeeRequirementsDto(bool Ready, IReadOnlyList<FeeRequirementDto> Reasons);

/// <summary>Fila de la vista previa: una unidad del mes, con su cálculo.</summary>
public sealed record FeePreviewRowDto(
    Guid UnitId, string TowerName, string Number,
    decimal Base, decimal Parking, decimal Storage, decimal Extraordinary, decimal LateInterest, decimal CreditApplied, decimal Total,
    string? OwnerName = null, decimal Fine = 0, decimal ZoneFee = 0);

/// <summary>
/// Vista previa del mes (CU-1.02.02). <c>Rows</c> son solo las unidades que aún no tienen cuota en ese mes:
/// si el mes ya tiene cuotas, se generan las que faltan y nunca se duplica.
/// </summary>
public sealed record FeePreviewDto(
    string Period, DateOnly DueDate, int UnitsInComplex, int AlreadyGenerated, FeeStatus? ExistingStatus,
    IReadOnlyList<FeePreviewRowDto> Rows, decimal TotalAmount, int WithLateInterest);

/// <summary>Ajuste a mano de una unidad (CU-1.02.03).</summary>
public sealed record FeeAdjustment(Guid UnitId, decimal Total, string Reason);

public sealed record GenerateFeesResultDto(string Period, DateOnly DueDate, int Created, int Skipped, int Adjusted, decimal TotalAmount, FeeStatus Status);

public sealed record FeeDto(
    Guid Id, Guid UnitId, string TowerName, string Number, string Period, DateOnly DueDate,
    decimal Base, decimal Parking, decimal Storage, decimal Extraordinary, decimal LateInterest, decimal CreditApplied,
    decimal CalculatedTotal, decimal Total, bool Adjusted, string? AdjustmentReason, FeeStatus Status,
    IReadOnlyList<ExtraordinaryItemDto>? ExtraordinaryItems = null, decimal Fine = 0, IReadOnlyList<Rexi.Application.Fines.FineItemDto>? FineItems = null,
    decimal ZoneFee = 0, IReadOnlyList<Rexi.Application.Bookings.ZoneFeeItemDto>? ZoneFeeItems = null);

/// <summary>Textos de A5 Generar cuotas (rexi-frontend › administradora/cuotas/generar).</summary>
public static class FeeErrors
{
    public const string BlockedCode = "requisitos-pendientes";

    public static Error Blocked(IReadOnlyList<FeeRequirementDto> reasons) => new(
        ErrorKind.Conflict, "Aún no se pueden generar cuotas",
        Extensions: new Dictionary<string, object?> { ["code"] = BlockedCode, ["reasons"] = reasons });

    public static readonly Error NoDraft = new(ErrorKind.NotFound, "No hay un borrador de cuotas para ese mes.");
}
