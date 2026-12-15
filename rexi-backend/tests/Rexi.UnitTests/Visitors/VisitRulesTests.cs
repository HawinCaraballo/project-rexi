using Rexi.Domain.Visitors;

namespace Rexi.UnitTests.Visitors;

/// <summary>CU-1.04.08: estado del QR a una hora dada, en la zona de Bogotá.</summary>
public sealed class VisitRulesTests
{
    // Viernes 11 dic 2026, 10:00 en Bogotá (el «ahora» del prototipo).
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, Colombia.Offset);

    private static Visit OneTime(int startHour, int hours) => new()
    {
        Kind = VisitKind.OneTime,
        StartsAt = new DateTimeOffset(2026, 12, 11, startHour, 0, 0, Colombia.Offset),
        EndsAt = new DateTimeOffset(2026, 12, 11, startHour, 0, 0, Colombia.Offset).AddHours(hours),
    };

    private static Visit Frequent(int[] days, string from, string to, DateOnly? end = null) => new()
    {
        Kind = VisitKind.Frequent,
        StartsAt = Now.AddDays(-30),
        Days = [.. days],
        From = TimeOnly.Parse(from),
        To = TimeOnly.Parse(to),
        EndDate = end,
    };

    [Fact]
    public void Puntual_vigente_dentro_de_su_horario() => Assert.Equal(VisitStatus.Valid, VisitRules.StatusAt(OneTime(9, 9), Now));

    [Fact]
    public void Puntual_que_empieza_despues_aun_no_es_vigente() => Assert.Equal(VisitStatus.NotYetValid, VisitRules.StatusAt(OneTime(15, 4), Now));

    [Fact]
    public void Puntual_pasada_su_hora_vence() => Assert.Equal(VisitStatus.Expired, VisitRules.StatusAt(OneTime(6, 2), Now));

    [Fact]
    public void Cancelada_gana_sobre_todo()
    {
        var v = OneTime(9, 9);
        v.CancelledAt = Now.AddMinutes(-5);
        Assert.Equal(VisitStatus.Cancelled, VisitRules.StatusAt(v, Now));
    }

    [Fact]
    public void Frecuente_de_lunes_a_viernes_en_su_franja() =>
        Assert.Equal(VisitStatus.Valid, VisitRules.StatusAt(Frequent([1, 2, 3, 4, 5], "07:00", "17:00"), Now));

    [Fact]
    public void Frecuente_solo_sabados_esta_fuera_de_horario() =>
        Assert.Equal(VisitStatus.OutsideHours, VisitRules.StatusAt(Frequent([6], "07:00", "17:00"), Now));

    [Fact]
    public void Frecuente_con_fin_pasado_vence() =>
        Assert.Equal(VisitStatus.Expired, VisitRules.StatusAt(Frequent([1, 2, 3, 4, 5], "07:00", "17:00", new DateOnly(2026, 11, 30)), Now));

    [Fact]
    public void Franja_que_cruza_la_medianoche_sigue_vigente_de_madrugada()
    {
        // Jueves 22:00 a viernes 06:00: el viernes a las 03:00 cuenta la franja del jueves.
        var v = Frequent([4], "22:00", "06:00");
        Assert.Equal(VisitStatus.Valid, VisitRules.StatusAt(v, new DateTimeOffset(2026, 12, 11, 3, 0, 0, Colombia.Offset)));
        Assert.Equal(VisitStatus.OutsideHours, VisitRules.StatusAt(v, Now));
    }

    [Fact]
    public void La_hora_se_lee_en_Bogota_aunque_llegue_en_UTC() =>
        // 15:00 UTC = 10:00 en Bogotá.
        Assert.Equal(VisitStatus.Valid, VisitRules.StatusAt(Frequent([5], "09:00", "11:00"), new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero)));
}
