using Rexi.Domain.Finance;

namespace Rexi.UnitTests.Finance;

public class ExtraordinaryDistributionTests
{
    private static readonly Guid A = Guid.CreateVersion7(), B = Guid.CreateVersion7(), C = Guid.CreateVersion7();

    [Fact]
    public void Por_coeficiente_reparte_en_proporcion()
    {
        var shares = ExtraordinaryDistribution.ByCoefficient(10_000_000, [(A, 25m), (B, 25m), (C, 50m)]);
        Assert.Equal(2_500_000, shares[A]);
        Assert.Equal(2_500_000, shares[B]);
        Assert.Equal(5_000_000, shares[C]);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(1_000_001)]
    [InlineData(9_999_999)]
    public void La_suma_de_las_partes_es_exactamente_el_total_aunque_se_redondee(decimal total)
    {
        var shares = ExtraordinaryDistribution.ByCoefficient(total, [(A, 33.333m), (B, 33.333m), (C, 33.334m)]);
        Assert.Equal(total, shares.Values.Sum());
        Assert.All(shares.Values, v => Assert.Equal(v, Math.Round(v, 0)));
    }

    [Fact]
    public void La_diferencia_de_redondeo_va_a_la_unidad_de_mayor_coeficiente()
    {
        // 100 entre tres partes casi iguales: 33,33 / 33,33 / 33,34 → la última (mayor coeficiente) absorbe el sobrante.
        var shares = ExtraordinaryDistribution.ByCoefficient(100, [(A, 33.333m), (B, 33.333m), (C, 33.334m)]);
        Assert.Equal(34, shares[C]);
        Assert.Equal(33, shares[A]);
    }

    [Fact]
    public void Sin_coeficientes_no_hay_reparto()
    {
        Assert.Empty(ExtraordinaryDistribution.ByCoefficient(1_000_000, [(A, 0m), (B, 0m)]));
        Assert.Empty(ExtraordinaryDistribution.ByCoefficient(1_000_000, []));
    }

    [Fact]
    public void Valor_fijo_es_el_mismo_para_cada_unidad()
    {
        var shares = ExtraordinaryDistribution.Fixed(50_000, [A, B, C]);
        Assert.All(shares.Values, v => Assert.Equal(50_000, v));
        Assert.Equal(3, shares.Count);
    }

    [Fact]
    public void Cancelar_deja_el_estado_el_motivo_y_la_hora()
    {
        var charge = new ExtraordinaryCharge { Name = "Fachada" };
        var now = DateTimeOffset.UtcNow;
        charge.Cancel("  La asamblea lo retiró  ", now);
        Assert.Equal(ExtraordinaryChargeStatus.Cancelled, charge.Status);
        Assert.Equal("La asamblea lo retiró", charge.CancelReason);
        Assert.Equal(now, charge.CancelledAt);
    }

    [Fact]
    public void El_mes_de_cobro_sale_de_la_fecha()
    {
        Assert.Equal("2027-03", new ExtraordinaryCharge { ChargeDate = new DateOnly(2027, 3, 15) }.Period);
    }
}
