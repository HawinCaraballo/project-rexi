using Rexi.Application.Bookings;
using Rexi.Domain.Bookings;
using Rexi.Domain.Visitors;

namespace Rexi.UnitTests.Bookings;

/// <summary>CU-1.07.08 y .10: bloques, estados, reglas y plazo para cancelar, con las zonas del prototipo.</summary>
public sealed class BookingRulesTests
{
    // Viernes 11 dic 2026, 10:00 en Bogotá (el «ahora» del prototipo).
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, Colombia.Offset);
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static BookingZone Zone(int block, int opens, int closes, int notice = 0, int max = 8, params int[] closed) => new()
    {
        Name = "Zona", Capacity = 20, BlockHours = block, NoticeDays = notice, CancelHours = 24, MaxPerMonth = max,
        Schedule = Enumerable.Range(0, 7).Where(d => !closed.Contains(d)).Select(d => new ZoneDay { Day = d, Opens = opens, Closes = closes }).ToList(),
    };

    private static Booking Of(BookingZone z, DateOnly date, int hour, BookingStatus status = BookingStatus.Confirmed, Guid? unit = null) => new()
    {
        ZoneId = z.Id, UnitId = unit ?? Guid.Empty, BookedByName = "Residente", Date = date, Hour = hour, EndHour = hour + z.BlockHours,
        Status = status, CancelHours = z.CancelHours,
    };

    [Fact]
    public void Los_bloques_caben_enteros_en_el_horario_del_dia()
    {
        // Salón: de 10 a 22 en bloques de 4; cerrado los lunes.
        var salon = Zone(4, 10, 22, closed: 1);
        Assert.Equal([10, 14, 18], BookingRules.Blocks(salon, new DateOnly(2026, 12, 12)));
        Assert.Empty(BookingRules.Blocks(salon, new DateOnly(2026, 12, 14)));
        // BBQ: de 12 a 21 en bloques de 3.
        Assert.Equal([12, 15, 18], BookingRules.Blocks(Zone(3, 12, 21), Today));
    }

    [Fact]
    public void Estado_del_bloque_libre_ocupado_o_no_disponible()
    {
        var z = Zone(3, 12, 21);
        var otro = Zone(3, 12, 21);
        var dia = new DateOnly(2026, 12, 13);
        var activas = new[] { Of(z, dia, 15), Of(z, dia, 18, BookingStatus.Cancelled), Of(otro, dia, 12) };
        Assert.Equal(BlockState.Taken, BookingRules.StateOf(z, dia, 15, Now, [], activas));
        Assert.Equal(BlockState.Free, BookingRules.StateOf(z, dia, 18, Now, [], activas));
        Assert.Equal(BlockState.Free, BookingRules.StateOf(z, dia, 12, Now, [], activas));
        // Una hora que no es inicio de bloque, un día pasado y uno bloqueado no están disponibles.
        Assert.Equal(BlockState.Unavailable, BookingRules.StateOf(z, dia, 13, Now, [], activas));
        Assert.Equal(BlockState.Unavailable, BookingRules.StateOf(z, Today.AddDays(-1), 12, Now, [], []));
        var bloqueo = new ZoneClosure { ZoneId = z.Id, From = dia, To = dia, Reason = "Pintura" };
        Assert.Equal(BlockState.Unavailable, BookingRules.StateOf(z, dia, 18, Now, [bloqueo], []));
        Assert.Equal(BlockState.Free, BookingRules.StateOf(z, dia, 18, Now, [new ZoneClosure { ZoneId = z.Id, From = dia, To = dia, Reason = "x", RemovedAt = Now }], []));
    }

    [Fact]
    public void Hoy_solo_quedan_los_bloques_que_aun_no_empiezan()
    {
        var cancha = Zone(1, 6, 21);
        Assert.Equal(BlockState.Unavailable, BookingRules.StateOf(cancha, Today, 10, Now, [], []));
        Assert.Equal(BlockState.Free, BookingRules.StateOf(cancha, Today, 11, Now, [], []));
    }

    [Fact]
    public void Una_reserva_de_un_bloque_anterior_mas_largo_tambien_ocupa()
    {
        // Las reservas guardan su bloque: si la zona pasó de 4 a 2 horas, la de 10 a 14 ocupa también el de 12.
        var z = Zone(2, 10, 22);
        var vieja = new Booking { ZoneId = z.Id, BookedByName = "R", Date = Today.AddDays(2), Hour = 10, EndHour = 14, Status = BookingStatus.Pending };
        Assert.Equal(BlockState.Taken, BookingRules.StateOf(z, Today.AddDays(2), 12, Now, [], [vieja]));
        Assert.Equal(BlockState.Free, BookingRules.StateOf(z, Today.AddDays(2), 14, Now, [], [vieja]));
    }

    [Fact]
    public void El_maximo_al_mes_va_antes_que_la_antelacion()
    {
        var salon = Zone(4, 10, 22, notice: 3, max: 1);
        var unidad = Guid.NewGuid();
        var mia = Of(salon, new DateOnly(2026, 12, 20), 18, BookingStatus.Pending, unidad);
        var r = BookingRules.BrokenRule(salon, new DateOnly(2026, 12, 12), Today, [mia]);
        Assert.Equal(BookingRuleKind.MaxPerMonth, r!.Kind);
        Assert.Equal((1, 1, 12), (r.Used, r.Max, r.Month));
        // En enero no cuenta la de diciembre; con 3 días de antelación, el 12 de enero cumple.
        Assert.Null(BookingRules.BrokenRule(salon, new DateOnly(2027, 1, 12), Today, [mia]));
    }

    [Fact]
    public void La_antelacion_sugiere_desde_que_dia()
    {
        var bbq = Zone(3, 12, 21, notice: 1, max: 2);
        var r = BookingRules.BrokenRule(bbq, Today, Today, []);
        Assert.Equal(BookingRuleKind.Notice, r!.Kind);
        Assert.Equal(new DateOnly(2026, 12, 12), r.From);
        Assert.Null(BookingRules.BrokenRule(bbq, Today.AddDays(1), Today, []));
        Assert.Null(BookingRules.BrokenRule(bbq, Today.AddDays(1), Today, [Of(bbq, Today.AddDays(2), 12, BookingStatus.Cancelled)]));
    }

    [Fact]
    public void Se_cancela_solo_antes_del_plazo_de_la_reserva()
    {
        var z = Zone(3, 12, 21);
        Assert.True(BookingRules.CanCancel(Of(z, new DateOnly(2026, 12, 13), 15), Now));
        // Empieza el sábado 12 a las 9: faltan 23 horas y el plazo era 24.
        Assert.False(BookingRules.CanCancel(Of(z, new DateOnly(2026, 12, 12), 9), Now));
        Assert.False(BookingRules.CanCancel(Of(z, new DateOnly(2026, 12, 13), 15, BookingStatus.Cancelled), Now));
    }

    [Fact]
    public void La_pendiente_se_cancela_sola_24_horas_antes_de_empezar()
    {
        var z = Zone(4, 10, 22);
        // Sábado 12 a las 10:00: faltan justo 24 horas, ya no se puede aprobar; a las 14:00 todavía sí.
        Assert.True(BookingRules.Unanswered(Of(z, new DateOnly(2026, 12, 12), 10, BookingStatus.Pending), Now));
        Assert.False(BookingRules.Unanswered(Of(z, new DateOnly(2026, 12, 12), 14, BookingStatus.Pending), Now));
        Assert.False(BookingRules.Unanswered(Of(z, new DateOnly(2026, 12, 12), 10), Now));
    }
}
