using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.UnitTests.Parcels;

/// <summary>La encomienda de ejemplo «entregada hoy» lo es a cualquier hora, también recién pasada la medianoche en Colombia.</summary>
public class DemoDeliveryTests
{
    [Theory]
    [InlineData("2026-12-23T00:00:00-05:00", "2026-12-23T00:00:00-05:00")]
    [InlineData("2026-12-23T00:24:00-05:00", "2026-12-23T00:00:00-05:00")]
    [InlineData("2026-12-23T00:30:00-05:00", "2026-12-23T00:00:00-05:00")]
    [InlineData("2026-12-23T10:00:00-05:00", "2026-12-23T09:30:00-05:00")]
    [InlineData("2026-12-23T19:10:00-05:00", "2026-12-23T18:40:00-05:00")]
    public void Siempre_cae_en_el_dia_de_hoy(string now, string expected)
    {
        var moment = DateTimeOffset.Parse(now);
        var at = DevSeeder.DemoDeliveryAt(moment.ToUniversalTime());

        Assert.Equal(DateTimeOffset.Parse(expected), at);
        Assert.Equal(TimeSpan.Zero, at.Offset); // PostgreSQL solo guarda fechas en UTC.
        Assert.Equal(Colombia.Local(moment).Date, Colombia.Local(at).Date);
        Assert.True(at <= moment);
    }
}
