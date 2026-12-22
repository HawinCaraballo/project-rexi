namespace Rexi.Domain.Finance;

// Interés de mora y recordatorios (openspec/changes/interes-de-mora). *Supuesto* hasta el concepto del abogado:
// base, tasa máxima y tratamiento de multas y extraordinarias.

public enum LateInterestKind
{
    Off,
    /// <summary>Porcentaje mensual simple: saldo × tasa × días ÷ 30.</summary>
    MonthlyPercent,
    /// <summary>Pesos por cada día de mora de una cuota.</summary>
    FixedPerDay,
}

/// <summary>
/// Versión de la configuración de un conjunto. No se edita: cada cambio agrega una y rige desde <see cref="StartsOn"/>,
/// así una tasa nueva no recalcula los días anteriores.
/// </summary>
public sealed class LateInterestSetting
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public LateInterestKind Kind { get; init; }
    public decimal Value { get; init; }
    /// <summary>Tasa máxima legal mensual cuando se guardó: ningún cobro la supera.</summary>
    public decimal MaxMonthlyPercent { get; init; }
    /// <summary>Días antes del vencimiento en que se avisa.</summary>
    public int ReminderDays { get; init; } = DefaultReminderDays;
    public DateOnly StartsOn { get; init; }
    public required string ByName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>*Supuesto* de la especificación.</summary>
    public const int DefaultReminderDays = 5;
}

/// <summary>
/// Tramo de interés cobrado: los días (<see cref="From"/>, <see cref="To"/>] de una cuota vencida, sumados en la cuota
/// <see cref="FeeId"/>. Evita cobrar dos veces los mismos días y explica el cálculo.
/// </summary>
public sealed class LateInterestLine
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid UnitId { get; init; }
    /// <summary>La cuota vencida que genera el interés.</summary>
    public Guid SourceFeeId { get; init; }
    /// <summary>La cuota que lo cobra.</summary>
    public Guid FeeId { get; init; }
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public int Days { get; init; }
    public decimal Base { get; init; }
    public LateInterestKind Kind { get; init; }
    public decimal Value { get; init; }
    public decimal Amount { get; init; }
}

public enum PaymentReminderKind
{
    DueSoon,
    Overdue,
}

/// <summary>Recordatorio ya enviado de una cuota: la llave (cuota, tipo) impide repetirlo.</summary>
public sealed class PaymentReminder
{
    public Guid FeeId { get; init; }
    public PaymentReminderKind Kind { get; init; }
    public DateTimeOffset SentAt { get; init; }
}

/// <summary>Un tramo calculado, todavía sin cobrar.</summary>
public sealed record LateInterestSegment(DateOnly From, DateOnly To, int Days, decimal Base, LateInterestKind Kind, decimal Value, decimal Amount);

public static class LateInterestCalculator
{
    /// <summary>
    /// Interés simple de una cuota vencida hasta <paramref name="cutoff"/>, un tramo por cada configuración que rigió.
    /// Empieza al día siguiente del vencimiento o del último día ya cobrado. Ni el porcentaje ni el valor fijo superan la tasa máxima.
    /// </summary>
    public static IReadOnlyList<LateInterestSegment> For(
        decimal principal, DateOnly dueDate, DateOnly? chargedTo, DateOnly cutoff, IEnumerable<LateInterestSetting> settings, decimal? currentMax = null)
    {
        var from = chargedTo is { } c && c > dueDate ? c : dueDate;
        if (principal <= 0 || cutoff <= from) return [];
        var versions = settings.OrderBy(s => s.StartsOn).ThenBy(s => s.CreatedAt).ToList();
        var result = new List<LateInterestSegment>();
        for (var i = 0; i < versions.Count; i++)
        {
            var s = versions[i];
            if (s.Kind == LateInterestKind.Off) continue;
            var start = s.StartsOn > from ? s.StartsOn : from;
            var end = i + 1 < versions.Count && versions[i + 1].StartsOn < cutoff ? versions[i + 1].StartsOn : cutoff;
            var days = end.DayNumber - start.DayNumber;
            if (days <= 0) continue;
            var max = Math.Min(s.MaxMonthlyPercent, currentMax ?? s.MaxMonthlyPercent);
            var limit = Simple(principal, max, days);
            var raw = s.Kind == LateInterestKind.MonthlyPercent ? Simple(principal, s.Value, days) : s.Value * days;
            var amount = Math.Round(Math.Min(raw, limit), 0, MidpointRounding.AwayFromZero);
            if (amount > 0) result.Add(new(start, end, days, principal, s.Kind, s.Value, amount));
        }
        return result;
    }

    private static decimal Simple(decimal principal, decimal monthlyPercent, int days) => principal * monthlyPercent / 100m * days / 30m;

    /// <summary>
    /// Capital en mora de una cuota: lo pendiente sin interés (no se capitaliza), multas ni zonas comunes. *Supuesto:* un
    /// abono parcial se imputa primero al capital, que es lo más favorable al residente.
    /// </summary>
    public static decimal Principal(Fee fee, decimal pending) =>
        Math.Max(0, pending - fee.LateInterest - fee.FineAmount - fee.ZoneFeeAmount);
}
