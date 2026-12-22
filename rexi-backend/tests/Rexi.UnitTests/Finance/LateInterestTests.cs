using Rexi.Application.Finance;
using Rexi.Domain.Finance;

namespace Rexi.UnitTests.Finance;

/// <summary>Interés de mora simple (openspec/changes/interes-de-mora).</summary>
public class LateInterestTests
{
    private static readonly DateOnly Due = new(2027, 1, 15);

    private static LateInterestSetting Setting(LateInterestKind kind, decimal value, DateOnly? from = null, decimal max = 2) =>
        new() { Kind = kind, Value = value, MaxMonthlyPercent = max, StartsOn = from ?? new(2026, 1, 1), ByName = "Ana" };

    private static decimal Interest(decimal principal, int days, params LateInterestSetting[] settings) =>
        LateInterestCalculator.For(principal, Due, null, Due.AddDays(days), settings).Sum(s => s.Amount);

    [Fact]
    public void Cuota_vencida_con_porcentaje_mensual() =>
        Assert.Equal(3_000, Interest(400_000, 15, Setting(LateInterestKind.MonthlyPercent, 1.5m)));

    [Fact]
    public void Es_simple_dos_meses_cuestan_el_doble_de_uno() =>
        Assert.Equal(12_000, Interest(400_000, 60, Setting(LateInterestKind.MonthlyPercent, 1.5m)));

    [Fact]
    public void Cuota_al_dia_o_sin_configuracion_no_genera_interes()
    {
        var on = Setting(LateInterestKind.MonthlyPercent, 1.5m);
        Assert.Equal(0, Interest(400_000, 0, on));
        Assert.Equal(0, Interest(400_000, -3, on));
        Assert.Equal(0, Interest(0, 15, on));
        Assert.Equal(0, Interest(400_000, 15));
        Assert.Equal(0, Interest(400_000, 15, Setting(LateInterestKind.Off, 0)));
    }

    [Theory]
    [InlineData(333_333, 1, 167)] // 166,67
    [InlineData(333_333, 7, 1_167)] // 1.166,67
    [InlineData(100, 1, 0)]
    public void Redondea_al_peso(decimal principal, int days, decimal expected) =>
        Assert.Equal(expected, Interest(principal, days, Setting(LateInterestKind.MonthlyPercent, 1.5m)));

    [Fact]
    public void Valor_fijo_por_dia_sin_pasar_de_la_tasa_maxima()
    {
        Assert.Equal(1_500, Interest(400_000, 15, Setting(LateInterestKind.FixedPerDay, 100)));
        // $ 1.000 al día sobre $ 400.000 supera el 2 % mensual: se cobra el máximo.
        Assert.Equal(4_000, Interest(400_000, 15, Setting(LateInterestKind.FixedPerDay, 1_000)));
    }

    [Fact]
    public void Si_baja_la_tasa_maxima_legal_se_cobra_la_nueva() =>
        Assert.Equal(2_000, LateInterestCalculator.For(400_000, Due, null, Due.AddDays(15), [Setting(LateInterestKind.MonthlyPercent, 1.5m)], currentMax: 1).Sum(s => s.Amount));

    [Fact]
    public void Una_tasa_nueva_rige_desde_su_fecha_y_no_recalcula()
    {
        var segments = LateInterestCalculator.For(400_000, Due, null, Due.AddDays(30),
            [Setting(LateInterestKind.MonthlyPercent, 1.5m), Setting(LateInterestKind.MonthlyPercent, 1m, Due.AddDays(15))]);
        Assert.Equal([(15, 3_000m), (15, 2_000m)], segments.Select(s => (s.Days, s.Amount)));
        // Encender el interés hoy no cobra la mora de antes.
        Assert.Equal(0, Interest(400_000, 15, Setting(LateInterestKind.MonthlyPercent, 1.5m, Due.AddDays(15))));
    }

    [Fact]
    public void Los_dias_ya_cobrados_no_se_vuelven_a_cobrar()
    {
        var on = Setting(LateInterestKind.MonthlyPercent, 1.5m);
        var next = Assert.Single(LateInterestCalculator.For(400_000, Due, Due.AddDays(15), Due.AddDays(20), [on]));
        Assert.Equal((Due.AddDays(15), 5, 1_000m), (next.From, next.Days, next.Amount));
        Assert.Empty(LateInterestCalculator.For(400_000, Due, Due.AddDays(15), Due.AddDays(15), [on]));
    }

    [Fact]
    public void No_hay_interes_sobre_interes_ni_sobre_multas()
    {
        var fee = new Fee { Total = 460_000, BaseAmount = 400_000, LateInterest = 10_000, FineAmount = 30_000, ZoneFeeAmount = 20_000 };
        Assert.Equal(400_000, LateInterestCalculator.Principal(fee, 460_000));
        Assert.Equal(100_000, LateInterestCalculator.Principal(fee, 160_000));
        Assert.Equal(0, LateInterestCalculator.Principal(fee, 50_000));
    }

    [Fact]
    public void Una_unidad_al_dia_no_genera_interes_y_un_abono_baja_la_base()
    {
        var fee = new Fee { UnitId = Guid.NewGuid(), Period = "2027-01", DueDate = Due, BaseAmount = 400_000, Total = 400_000, Status = FeeStatus.Sent };
        LateInterestSetting[] on = [Setting(LateInterestKind.MonthlyPercent, 1.5m)];
        Payment Pay(decimal amount) => new() { UnitId = fee.UnitId, Amount = amount, Status = PaymentStatus.Applied, PaidOn = Due };
        decimal Total(params Payment[] p) => LateInterestBilling.ForUnit([fee], p, on, [], Due.AddDays(15), 2).Sum(x => x.Segment.Amount);
        Assert.Equal(3_000, Total());
        Assert.Equal(1_500, Total(Pay(200_000)));
        Assert.Equal(0, Total(Pay(400_000)));
    }
}
