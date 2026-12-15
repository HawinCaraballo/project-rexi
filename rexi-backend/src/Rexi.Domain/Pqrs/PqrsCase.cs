using Rexi.Domain.Visitors;

namespace Rexi.Domain.Pqrs;

public enum PqrsType
{
    Petition,
    Complaint,
    Claim,
    Suggestion,
}

public enum PqrsCategory
{
    Noise,
    Maintenance,
    Security,
    Billing,
    Other,
}

public enum PqrsStatus
{
    Received,
    InProgress,
    Answered,
    Closed,
}

public enum PqrsEventKind
{
    Filed,
    Note,
    Answer,
    Reopened,
    Closed,
}

/// <summary>Cómo se cerró: lo confirmó el residente, se cerró sola o terminó el contrato del arrendatario (F8).</summary>
public enum PqrsClosure
{
    Resident,
    Automatic,
    ContractEnded,
}

public enum PqrsDeadlineState
{
    OnTime,
    DueSoon,
    Overdue,
}

/// <summary>
/// CU-1.08.05 a .08. Privada (solo la ven quienes viven en la unidad y la administración) y no anónima:
/// queda a nombre de la unidad. Se reabre una sola vez.
/// </summary>
public sealed class PqrsCase
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public int Year { get; init; }
    public int Sequence { get; init; }
    public Guid UnitId { get; init; }
    public Guid AuthorResidentId { get; init; }
    public Guid AuthorUserId { get; init; }
    public required string AuthorName { get; init; }
    public PqrsType Type { get; init; }
    public PqrsCategory Category { get; init; }
    public required string Text { get; init; }
    public PqrsStatus Status { get; set; }
    public bool Reopened { get; set; }

    /// <summary>La anterior, si esta se creó porque aquella ya se había reabierto (CU-1.08.08-05).</summary>
    public Guid? LinkedToId { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Desde cuándo corre el plazo: al radicarla, y de nuevo al reabrirla.</summary>
    public DateTimeOffset DeadlineFrom { get; set; }

    public DateTimeOffset? AnsweredAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public PqrsClosure? Closure { get; set; }

    /// <summary>Ya se avisó a la administradora que lleva 10 días hábiles sin respuesta (CU-1.08.06-05).</summary>
    public DateTimeOffset? AlertedAt { get; set; }

    public List<PqrsEvent> Events { get; init; } = [];

    public string Number => PqrsRules.Number(Year, Sequence);

    /// <summary>Por responder: recibida o en trámite.</summary>
    public bool Pending => Status is PqrsStatus.Received or PqrsStatus.InProgress;
}

public sealed class PqrsEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid CaseId { get; init; }
    public DateTimeOffset At { get; init; }
    public PqrsEventKind Kind { get; init; }

    /// <summary>Quién lo hizo. Con varias administradoras, la bandeja muestra quién respondió.</summary>
    public required string By { get; init; }

    public string? Text { get; init; }
}

public sealed record PqrsDeadline(PqrsDeadlineState State, DateOnly Due, int Left);

public static class PqrsRules
{
    /// <summary>*Supuesto* (prototipo): 15 días hábiles. El plazo legal se confirma con el abogado.</summary>
    public const int DeadlineBusinessDays = 15;

    /// <summary>A los 10 días hábiles sin respuesta se avisa a la administradora.</summary>
    public const int AlertBusinessDays = 10;

    /// <summary>Días calendario después de la respuesta para el cierre automático.</summary>
    public const int AutoCloseDays = 5;

    public static string Number(int year, int sequence) => $"PQRS-{year}-{sequence:000}";

    public static DateOnly Day(DateTimeOffset t) => DateOnly.FromDateTime(Colombia.Local(t).DateTime);

    public static PqrsDeadline Deadline(PqrsCase p, DateTimeOffset now)
    {
        var start = Day(p.DeadlineFrom);
        var used = ColombiaHolidays.BusinessDaysBetween(start, Day(now));
        var left = DeadlineBusinessDays - used;
        var state = left < 0 ? PqrsDeadlineState.Overdue : used >= AlertBusinessDays ? PqrsDeadlineState.DueSoon : PqrsDeadlineState.OnTime;
        return new PqrsDeadline(state, ColombiaHolidays.AddBusinessDays(start, DeadlineBusinessDays), left);
    }

    /// <summary>Respondida: se cierra sola este día si el residente no la confirma ni la reabre.</summary>
    public static DateOnly? AutoCloseOn(PqrsCase p) =>
        p.Status == PqrsStatus.Answered && p.AnsweredAt is { } at ? Day(at).AddDays(AutoCloseDays) : null;
}

/// <summary>
/// Festivos de Colombia (Ley 51 de 1983): fijos, los que se trasladan al lunes y los que dependen de la Pascua.
/// </summary>
public static class ColombiaHolidays
{
    public static bool IsHoliday(DateOnly d) => Of(d.Year).Contains(d);

    public static bool IsBusinessDay(DateOnly d) => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !IsHoliday(d);

    /// <summary>Días hábiles después de <paramref name="from"/> hasta <paramref name="to"/>, incluido.</summary>
    public static int BusinessDaysBetween(DateOnly from, DateOnly to)
    {
        var n = 0;
        for (var d = from.AddDays(1); d <= to; d = d.AddDays(1))
            if (IsBusinessDay(d)) n++;
        return n;
    }

    public static DateOnly AddBusinessDays(DateOnly from, int days)
    {
        var d = from;
        for (var k = 0; k < days;)
        {
            d = d.AddDays(1);
            if (IsBusinessDay(d)) k++;
        }
        return d;
    }

    public static IReadOnlySet<DateOnly> Of(int year)
    {
        var easter = Easter(year);
        var days = new HashSet<DateOnly>
        {
            new(year, 1, 1), new(year, 5, 1), new(year, 7, 20), new(year, 8, 7), new(year, 12, 8), new(year, 12, 25),
            easter.AddDays(-3), easter.AddDays(-2),
            NextMonday(easter.AddDays(39)), NextMonday(easter.AddDays(60)), NextMonday(easter.AddDays(68)),
        };
        foreach (var (m, d) in new[] { (1, 6), (3, 19), (6, 29), (8, 15), (10, 12), (11, 1), (11, 11) })
            days.Add(NextMonday(new DateOnly(year, m, d)));
        return days;
    }

    private static DateOnly NextMonday(DateOnly d) => d.AddDays(((int)DayOfWeek.Monday - (int)d.DayOfWeek + 7) % 7);

    /// <summary>Domingo de Pascua (algoritmo gregoriano anónimo).</summary>
    private static DateOnly Easter(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(y, month, day);
    }
}
