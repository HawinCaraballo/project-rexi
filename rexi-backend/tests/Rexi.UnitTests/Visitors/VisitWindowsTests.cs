using Rexi.Domain.Visitors;

namespace Rexi.UnitTests.Visitors;

/// <summary>CU-1.09.11: los ratos que lleva la lista descargada dicen lo mismo que `StatusAt` a cualquier hora.</summary>
public sealed class VisitWindowsTests
{
    // Viernes 11 dic 2026, 21:00 en Bogotá: un turno de noche.
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 21, 0, 0, Colombia.Offset);

    public static TheoryData<string, Visit> Visits() => new()
    {
        { "puntual adentro del rato", new() { Kind = VisitKind.OneTime, StartsAt = Now.AddHours(-1), EndsAt = Now.AddHours(3) } },
        { "puntual más tarde", new() { Kind = VisitKind.OneTime, StartsAt = Now.AddHours(5), EndsAt = Now.AddHours(20) } },
        { "puntual vencida", new() { Kind = VisitKind.OneTime, StartsAt = Now.AddHours(-9), EndsAt = Now.AddHours(-1) } },
        { "frecuente de día", Frequent([5, 6], "07:00", "17:00") },
        { "frecuente que pasa la medianoche", Frequent([4, 5], "22:00", "06:00") },
        { "frecuente que termina hoy", Frequent([4, 5], "22:00", "06:00", new DateOnly(2026, 12, 11)) },
        { "frecuente de otro día", Frequent([2], "00:00", "23:59") },
        { "cancelada", new() { Kind = VisitKind.OneTime, StartsAt = Now.AddHours(-1), EndsAt = Now.AddHours(3), CancelledAt = Now.AddHours(-1) } },
    };

    private static Visit Frequent(int[] days, string from, string to, DateOnly? end = null) => new()
    {
        Kind = VisitKind.Frequent, StartsAt = Now.AddDays(-30), Days = [.. days], From = TimeOnly.Parse(from), To = TimeOnly.Parse(to), EndDate = end,
    };

    [Theory]
    [MemberData(nameof(Visits))]
    public void Coinciden_con_el_estado(string caso, Visit v)
    {
        var windows = VisitRules.Windows(v, Now, Now.AddHours(12)).ToList();
        // Cada 7 minutos: no cae justo en los bordes.
        for (var t = Now.AddMinutes(1); t < Now.AddHours(12); t = t.AddMinutes(7))
            Assert.True(windows.Any(w => t >= w.From && t <= w.Until) == (VisitRules.StatusAt(v, t) == VisitStatus.Valid), $"{caso}: {t:HH:mm}");
    }

    [Fact]
    public void Cancelada_despues_de_entrar_no_cambia_lo_que_ya_paso()
    {
        var v = new Visit { Kind = VisitKind.OneTime, StartsAt = Now.AddHours(-2), EndsAt = Now.AddHours(2), CancelledAt = Now };
        Assert.Equal(VisitStatus.Valid, VisitRules.StatusAt(v, Now.AddMinutes(-1)));
        Assert.Equal(VisitStatus.Cancelled, VisitRules.StatusAt(v, Now));
    }
}
