using System.Globalization;
using Rexi.Domain.Common;

namespace Rexi.Domain.Finance;

/// <summary>Estados de una cuota (E02 › CU-1.02.04 y .05). El borrador no lo ven los residentes.</summary>
public enum FeeStatus
{
    Draft,
    Sent,
    /// <summary>Anulada: no se borra, queda en el historial.</summary>
    Voided,
}

/// <summary>
/// Cuota de administración de una unidad en un mes (E02). Los valores van en pesos, sin decimales.
/// Total = base + parqueadero + depósito + extraordinaria + multas + interés de mora − saldo a favor, salvo que se ajuste a mano.
/// </summary>
public sealed class Fee : AuditableEntity
{
    public Guid ComplexId { get; set; }
    public Guid UnitId { get; set; }
    /// <summary>Mes de la cuota, «2027-01».</summary>
    public string Period { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal ParkingAmount { get; set; }
    public decimal StorageAmount { get; set; }
    public decimal ExtraordinaryAmount { get; set; }
    /// <summary>Multas firmes de la unidad cobradas en esta cuota (openspec/changes/agregar-multas).</summary>
    public decimal FineAmount { get; set; }

    /// <summary>Canon de zonas comunes de las reservas realizadas que esta cuota cobra (línea «Zonas comunes»).</summary>
    public decimal ZoneFeeAmount { get; set; }
    public decimal LateInterest { get; set; }
    public decimal CreditApplied { get; set; }
    /// <summary>Calculado antes del ajuste a mano.</summary>
    public decimal CalculatedTotal { get; set; }
    /// <summary>Ajuste a mano (CU-1.02.03): el total queda en este valor y el motivo en el historial.</summary>
    public string? AdjustmentReason { get; set; }
    public decimal Total { get; set; }
    public FeeStatus Status { get; set; } = FeeStatus.Draft;
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }

    public bool IsAdjusted => AdjustmentReason is not null;
}

/// <summary>Mes de cobro en formato «yyyy-MM».</summary>
public readonly record struct FeePeriod(int Year, int Month)
{
    public static bool TryParse(string? text, out FeePeriod period)
    {
        period = default;
        if (!DateOnly.TryParseExact($"{text}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return false;
        period = new FeePeriod(d.Year, d.Month);
        return true;
    }

    /// <summary>Día límite dentro del mes (1 a 28, así existe en todos los meses).</summary>
    public DateOnly DueDate(int day) => new(Year, Month, Math.Clamp(day, 1, 28));

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}
