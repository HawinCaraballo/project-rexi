using Rexi.Domain.Common;

namespace Rexi.Domain.Visitors;

public enum VisitKind
{
    OneTime,
    Frequent,
}

/// <summary>Lo que portería ve al leer el QR (CU-1.04.08). «Otro conjunto» lo decide quien consulta.</summary>
public enum VisitStatus
{
    Valid,
    NotYetValid,
    OutsideHours,
    Expired,
    Cancelled,
}

/// <summary>Visita que registra el residente (E04): puntual de máximo 24 horas o frecuente por días y franja.</summary>
public sealed class Visit : AuditableEntity
{
    public Guid ComplexId { get; set; }
    public Guid UnitId { get; set; }
    public Guid ResidentUserId { get; set; }
    public VisitKind Kind { get; set; }
    public string VisitorName { get; set; } = "";
    public string? VisitorDocument { get; set; }
    public string? Plate { get; set; }

    /// <summary>Código de 6 caracteres bajo el QR, sin O, 0, I ni 1; único.</summary>
    public string ShortCode { get; set; } = "";

    /// <summary>Contenido del QR: un valor opaco, distinto del id.</summary>
    public string QrToken { get; set; } = "";

    /// <summary>Puntual: inicio de la visita. Frecuente: fecha de alta.</summary>
    public DateTimeOffset StartsAt { get; set; }

    /// <summary>Puntual: inicio más la duración.</summary>
    public DateTimeOffset? EndsAt { get; set; }

    /// <summary>Frecuente: días de la semana (0 domingo a 6 sábado).</summary>
    public List<int> Days { get; set; } = [];
    public TimeOnly? From { get; set; }
    public TimeOnly? To { get; set; }
    public DateOnly? EndDate { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? EnteredAt { get; set; }
    public DateTimeOffset? ExitedAt { get; set; }
    /// <summary>Al entrar ocupó un cupo de visitantes (con vehículo, con cupo y la placa no es de la unidad). La salida lo libera.</summary>
    public bool UsesVisitorParking { get; set; }
    /// <summary>Registro rápido de portería: el residente la autorizó por teléfono (CU-1.05.08).</summary>
    public bool AuthorizedByCall { get; init; }
    /// <summary>Último aviso al residente de que la visita venció y sigue adentro (CU-1.04.10). Se repite tras extender o tras una nueva entrada.</summary>
    public DateTimeOffset? OverdueNotifiedAt { get; set; }

    public bool IsInside => EnteredAt is not null && ExitedAt is null;
}

/// <summary>Hora de Colombia: UTC−5 todo el año, sin horario de verano (E00, CU-1.00.04).</summary>
public static class Colombia
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    public static DateTimeOffset Local(DateTimeOffset t) => t.ToOffset(Offset);

    public static DateTimeOffset At(DateOnly day, TimeOnly time) => new(day.ToDateTime(time), Offset);
}

/// <summary>CU-1.04.08: una sola función decide el estado de una visita a una hora dada (C4 y portería).</summary>
public static class VisitRules
{
    public static VisitStatus StatusAt(Visit v, DateTimeOffset now)
    {
        // A esa hora: lo registrado sin conexión se evalúa con la hora en que pasó.
        if (v.CancelledAt is { } cancelled && cancelled <= now) return VisitStatus.Cancelled;
        if (now < v.StartsAt) return VisitStatus.NotYetValid;
        if (v.Kind == VisitKind.OneTime) return v.EndsAt is { } end && now > end ? VisitStatus.Expired : VisitStatus.Valid;

        var local = Colombia.Local(now);
        var today = DateOnly.FromDateTime(local.DateTime);
        if (v.EndDate is { } last && today > last) return VisitStatus.Expired;
        return InWindow(v, local) ? VisitStatus.Valid : VisitStatus.OutsideHours;
    }

    /// <summary>
    /// Ratos entre `from` y `to` en que la visita vale, para la lista que portería guarda por si se cae internet.
    /// Una frecuente puede tener varios; una cancelada, ninguno.
    /// </summary>
    public static IEnumerable<(DateTimeOffset From, DateTimeOffset Until)> Windows(Visit v, DateTimeOffset from, DateTimeOffset to)
    {
        if (v.CancelledAt is not null) yield break;
        if (v.Kind == VisitKind.OneTime)
        {
            var end = v.EndsAt ?? to;
            if (v.StartsAt < to && end > from) yield return (v.StartsAt, end);
            yield break;
        }
        if (v.From is not { } start || v.To is not { } until) yield break;
        // Desde ayer: su franja puede terminar hoy de madrugada.
        for (var day = DateOnly.FromDateTime(Colombia.Local(from).DateTime).AddDays(-1); Colombia.At(day, TimeOnly.MinValue) < to; day = day.AddDays(1))
        {
            if (!v.Days.Contains((int)day.DayOfWeek)) continue;
            var opens = Colombia.At(day, start);
            var closes = Colombia.At(start < until ? day : day.AddDays(1), until);
            if (opens < v.StartsAt) opens = v.StartsAt;
            if (v.EndDate is { } last && closes > Colombia.At(last.AddDays(1), TimeOnly.MinValue)) closes = Colombia.At(last.AddDays(1), TimeOnly.MinValue);
            if (opens < closes && opens < to && closes > from) yield return (opens, closes);
        }
    }

    /// <summary>
    /// Dentro de la franja de hoy. Si «Hasta» es antes de «Desde», la franja termina al otro día:
    /// de madrugada cuenta la franja que empezó ayer.
    /// </summary>
    private static bool InWindow(Visit v, DateTimeOffset local)
    {
        if (v.From is not { } from || v.To is not { } to) return false;
        var time = TimeOnly.FromDateTime(local.DateTime);
        var day = (int)local.DayOfWeek;
        if (from < to) return v.Days.Contains(day) && time >= from && time <= to;
        var yesterday = (day + 6) % 7;
        return (v.Days.Contains(day) && time >= from) || (v.Days.Contains(yesterday) && time <= to);
    }
}
