using Rexi.Domain.Common;

namespace Rexi.Domain.Finance;

/// <summary>Cómo se reparte una cuota extraordinaria entre las unidades.</summary>
public enum ExtraordinarySplit
{
    /// <summary>Un valor total que se reparte según el coeficiente de cada unidad.</summary>
    ByCoefficient,
    /// <summary>El mismo valor para cada unidad.</summary>
    FixedPerUnit,
}

/// <summary>
/// Estado guardado de una cuota extraordinaria. «Cobrada» no se guarda: se deduce de que las cuotas que la incluyen
/// ya se enviaron (<see cref="ExtraordinaryCharge"/> no se puede editar ni cancelar desde entonces).
/// </summary>
public enum ExtraordinaryChargeStatus
{
    Active,
    Cancelled,
}

/// <summary>
/// Cuota extraordinaria de un conjunto (*Supuesto*, openspec/changes/cuota-extraordinaria): se cobra dentro de la cuota
/// del mes de <see cref="ChargeDate"/>. La parte de cada unidad se guarda al crearla (<see cref="ExtraordinaryChargeShare"/>).
/// </summary>
public sealed class ExtraordinaryCharge : AuditableEntity
{
    public Guid ComplexId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Reason { get; set; }
    /// <summary>Referencia del acta de la asamblea que la aprobó (Ley 675), si la hay.</summary>
    public string? ActReference { get; set; }
    public DateOnly ChargeDate { get; set; }
    public ExtraordinarySplit Split { get; set; }
    /// <summary>Valor total a repartir (por coeficiente) o valor por unidad (fijo).</summary>
    public decimal Amount { get; set; }
    public ExtraordinaryChargeStatus Status { get; set; } = ExtraordinaryChargeStatus.Active;
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }

    /// <summary>Mes de cobro, «2027-03».</summary>
    public string Period => new FeePeriod(ChargeDate.Year, ChargeDate.Month).ToString();

    public void Cancel(string? reason, DateTimeOffset now)
    {
        Status = ExtraordinaryChargeStatus.Cancelled;
        CancelledAt = now;
        CancelReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }
}

/// <summary>Parte de una unidad en una cuota extraordinaria. <c>FeeId</c> la liga a la cuota que la cobra.</summary>
public sealed class ExtraordinaryChargeShare : AuditableEntity
{
    public Guid ChargeId { get; set; }
    public Guid UnitId { get; set; }
    public decimal Amount { get; set; }
    public Guid? FeeId { get; set; }
}

/// <summary>Reparto de una extraordinaria (tarea 2.1): cada parte va al peso y la suma es exactamente el total.</summary>
public static class ExtraordinaryDistribution
{
    /// <summary>
    /// Reparte <paramref name="total"/> según los coeficientes. La diferencia de redondeo va a la unidad de mayor coeficiente
    /// (la primera si hay empate) para que la suma sea el total. Sin coeficientes (suma 0) no hay reparto posible.
    /// </summary>
    public static IReadOnlyDictionary<Guid, decimal> ByCoefficient(decimal total, IReadOnlyList<(Guid UnitId, decimal Coefficient)> units)
    {
        var sum = units.Sum(u => u.Coefficient);
        if (units.Count == 0 || sum <= 0) return new Dictionary<Guid, decimal>();
        var shares = units.ToDictionary(u => u.UnitId, u => Math.Round(total * u.Coefficient / sum, 0, MidpointRounding.AwayFromZero));
        var difference = Math.Round(total, 0, MidpointRounding.AwayFromZero) - shares.Values.Sum();
        if (difference != 0)
        {
            var largest = units.OrderByDescending(u => u.Coefficient).First().UnitId;
            shares[largest] += difference;
        }
        return shares;
    }

    public static IReadOnlyDictionary<Guid, decimal> Fixed(decimal perUnit, IReadOnlyList<Guid> unitIds) =>
        unitIds.ToDictionary(id => id, _ => Math.Round(perUnit, 0, MidpointRounding.AwayFromZero));
}
