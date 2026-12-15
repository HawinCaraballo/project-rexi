using Rexi.Domain.Bookings;

namespace Rexi.Application.Bookings;

/// <summary>
/// Una sola función decide cada bloque y cada regla (CU-1.07.08), para el calendario del residente y para guardar.
/// Todo en días y horas de Colombia.
/// </summary>
public static class BookingRules
{
    /// <summary>Horas de inicio de los bloques del día; vacío si la zona no abre ese día.</summary>
    public static IReadOnlyList<int> Blocks(BookingZone z, DateOnly date)
    {
        var day = z.Schedule.FirstOrDefault(d => d.Day == (int)date.DayOfWeek);
        if (day is null || z.BlockHours <= 0) return [];
        var list = new List<int>();
        for (var h = day.Opens; h + z.BlockHours <= day.Closes; h += z.BlockHours) list.Add(h);
        return list;
    }

    /// <summary>Cerrado, bloqueado, ya pasado o empezando ahora: «No disponible»; con otra reserva activa encima: «Ocupado».</summary>
    public static BlockState StateOf(
        BookingZone z, DateOnly date, int hour, DateTimeOffset nowLocal, IEnumerable<ZoneClosure> closures, IEnumerable<Booking> active)
    {
        var today = DateOnly.FromDateTime(nowLocal.DateTime);
        if (!Blocks(z, date).Contains(hour)) return BlockState.Unavailable;
        if (closures.Any(c => c.ZoneId == z.Id && c.RemovedAt is null && date >= c.From && date <= c.To)) return BlockState.Unavailable;
        if (date < today || (date == today && hour <= nowLocal.Hour)) return BlockState.Unavailable;
        var end = hour + z.BlockHours;
        return active.Any(b => b.ZoneId == z.Id && b.Active && b.Date == date && b.Hour < end && hour < b.EndHour) ? BlockState.Taken : BlockState.Free;
    }

    /// <summary>La regla que el día no cumple para la unidad; null si cumple. El máximo mensual va primero.</summary>
    public static BookingRuleDto? BrokenRule(BookingZone z, DateOnly date, DateOnly today, IEnumerable<Booking> unitActive)
    {
        var used = unitActive.Count(b => b.ZoneId == z.Id && b.Active && b.Date.Year == date.Year && b.Date.Month == date.Month);
        if (used >= z.MaxPerMonth) return new BookingRuleDto(BookingRuleKind.MaxPerMonth, used, z.MaxPerMonth, date.Month, z.NoticeDays, null);
        if (date.DayNumber - today.DayNumber < z.NoticeDays)
            return new BookingRuleDto(BookingRuleKind.Notice, used, z.MaxPerMonth, date.Month, z.NoticeDays, today.AddDays(z.NoticeDays));
        return null;
    }

    /// <summary>Se cancela solo antes del plazo que tenía la zona al reservar.</summary>
    public static bool CanCancel(Booking b, DateTimeOffset now) =>
        b.Active && Rexi.Domain.Visitors.Colombia.At(b.Date, new TimeOnly(b.Hour, 0)) - now > TimeSpan.FromHours(b.CancelHours);

    /// <summary>CU-1.07.11: si nadie responde, la pendiente se cancela sola 24 horas antes de empezar.</summary>
    public static readonly TimeSpan AnswerBefore = TimeSpan.FromHours(24);

    public static DateTimeOffset Start(Booking b) => Rexi.Domain.Visitors.Colombia.At(b.Date, new TimeOnly(b.Hour, 0));

    /// <summary>Pendiente que ya no se puede aprobar: empieza en 24 horas o menos.</summary>
    public static bool Unanswered(Booking b, DateTimeOffset now) => b.Status == BookingStatus.Pending && Start(b) - now <= AnswerBefore;
}
