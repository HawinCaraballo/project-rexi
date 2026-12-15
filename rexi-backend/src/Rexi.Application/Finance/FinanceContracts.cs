using Rexi.Application.Common;
using Rexi.Domain.Finance;

namespace Rexi.Application.Finance;

public interface IFinanceRepository
{
    /// <summary>Cuotas del mes que cuentan (borrador o enviadas); con <paramref name="includeVoided"/>, también las anuladas.</summary>
    Task<IReadOnlyList<Fee>> GetFeesAsync(Guid complexId, string period, bool includeVoided, CancellationToken ct);
    void AddFees(IEnumerable<Fee> fees);
    /// <summary>Cuotas enviadas de una unidad (las que ve el residente), de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<Fee>> GetSentFeesForUnitAsync(Guid unitId, CancellationToken ct);
    /// <summary>Pagos de una unidad que no están anulados, del más antiguo al más reciente.</summary>
    Task<IReadOnlyList<Payment>> GetPaymentsForUnitAsync(Guid unitId, CancellationToken ct);
    void AddPayment(Payment payment);
    /// <summary>Todos los pagos de una unidad, también los anulados (historial del estado de cuenta).</summary>
    Task<IReadOnlyList<Payment>> GetAllPaymentsForUnitAsync(Guid unitId, CancellationToken ct);
    /// <summary>Comprobantes en validación del conjunto, del más antiguo al más reciente.</summary>
    Task<IReadOnlyList<Payment>> GetPaymentsInValidationAsync(Guid complexId, CancellationToken ct);
    Task<Payment?> GetPaymentAsync(Guid complexId, Guid paymentId, CancellationToken ct);
    /// <summary>Referencias de los pagos aplicados del conjunto (aviso de referencia repetida).</summary>
    Task<HashSet<string>> GetAppliedReferencesAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Fee>> GetFeesByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Qué falta para generar cuotas. <c>Fix</c> dice dónde se corrige: estructura, datos-del-conjunto o importar.</summary>
public sealed record FeeRequirementDto(string Code, string Message, string Fix);

public sealed record FeeRequirementsDto(bool Ready, IReadOnlyList<FeeRequirementDto> Reasons);

/// <summary>Fila de la vista previa: una unidad del mes, con su cálculo.</summary>
public sealed record FeePreviewRowDto(
    Guid UnitId, string TowerName, string Number,
    decimal Base, decimal Parking, decimal Storage, decimal Extraordinary, decimal LateInterest, decimal CreditApplied, decimal Total);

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
    decimal CalculatedTotal, decimal Total, bool Adjusted, string? AdjustmentReason, FeeStatus Status);

/// <summary>Textos de A5 Generar cuotas (rexi-frontend › administradora/cuotas/generar).</summary>
public static class FeeErrors
{
    public const string BlockedCode = "requisitos-pendientes";

    public static Error Blocked(IReadOnlyList<FeeRequirementDto> reasons) => new(
        ErrorKind.Conflict, "Aún no se pueden generar cuotas",
        Extensions: new Dictionary<string, object?> { ["code"] = BlockedCode, ["reasons"] = reasons });

    public static readonly Error NoDraft = new(ErrorKind.NotFound, "No hay un borrador de cuotas para ese mes.");
}
