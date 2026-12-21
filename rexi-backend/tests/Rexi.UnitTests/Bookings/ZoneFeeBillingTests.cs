using Rexi.Application.Bookings;
using Rexi.Application.Finance;
using Rexi.Domain.Bookings;

namespace Rexi.UnitTests.Bookings;

public class ZoneFeeBillingTests
{
    private static Booking At(DateOnly date, int endHour) => new() { BookedByName = "Laura", Date = date, Hour = endHour - 1, EndHour = endHour, FeeAmount = 80_000 };

    // 2027-03-10 15:00 en Colombia (UTC-5) = 20:00 UTC.
    private static readonly DateTimeOffset Now = new(2027, 3, 10, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Una_reserva_de_ayer_ya_ocurrio()
    {
        Assert.True(ZoneFeeBilling.Realized(At(new DateOnly(2027, 3, 9), 10), Now));
    }

    [Fact]
    public void Una_reserva_de_hoy_ocurre_cuando_pasa_su_hora_de_fin()
    {
        var today = new DateOnly(2027, 3, 10);
        Assert.True(ZoneFeeBilling.Realized(At(today, 15), Now));
        Assert.False(ZoneFeeBilling.Realized(At(today, 16), Now));
    }

    [Fact]
    public void Una_reserva_futura_no_ha_ocurrido()
    {
        Assert.False(ZoneFeeBilling.Realized(At(new DateOnly(2027, 3, 11), 10), Now));
    }

    [Fact]
    public void El_total_de_la_cuota_suma_el_canon()
    {
        var a = new FeeAmounts(100_000, 0, 0, 0, 0, 0, Fine: 20_000, ZoneFee: 80_000);
        Assert.Equal(200_000, a.Total);
    }
}
