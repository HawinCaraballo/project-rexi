using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.UnitTests.Finance;

public class FeeCalculatorTests
{
    private static Complex PorCoeficiente(decimal? presupuesto = 307_200_000) =>
        new() { Name = "Conjunto", Nit = "900.000.001-0", Address = "Calle", City = "Montería", FeeMethod = FeeMethod.Coefficient, AnnualBudget = presupuesto };

    [Fact]
    public void Cuota_por_coeficiente_como_en_el_prototipo()
    {
        // Mirador del Sinú: 2,8125 % de $ 307.200.000 ÷ 12 = $ 720.000; 2,1875 % = $ 560.000.
        var complex = PorCoeficiente();
        Assert.Equal(720_000, FeeCalculator.For(complex, new Unit { Number = "101", Coefficient = 2.8125m }).Total);
        Assert.Equal(560_000, FeeCalculator.For(complex, new Unit { Number = "101", Coefficient = 2.1875m }).Total);
    }

    [Fact]
    public void Suma_parqueadero_y_deposito_por_separado()
    {
        var a = FeeCalculator.For(PorCoeficiente(120_000_000), new Unit { Number = "101", Coefficient = 2, ParkingCoefficient = 0.5m, StorageCoefficient = 0.25m });
        Assert.Equal(200_000, a.Base);
        Assert.Equal(50_000, a.Parking);
        Assert.Equal(25_000, a.Storage);
        Assert.Equal(275_000, a.Total);
    }

    [Fact]
    public void Redondea_al_peso()
    {
        var a = FeeCalculator.For(PorCoeficiente(100_000_000), new Unit { Number = "101", Coefficient = 1.33333m });
        Assert.Equal(111_111, a.Base);
    }

    [Fact]
    public void Cuota_fija_igual_para_todas()
    {
        var complex = new Complex { Name = "E", Nit = "1", Address = "a", City = "c", FeeMethod = FeeMethod.Fixed, FixedMonthlyFee = 560_000 };
        Assert.Equal(560_000, FeeCalculator.For(complex, new Unit { Number = "101", Coefficient = 9, ParkingCoefficient = 1 }).Total);
    }

    [Theory]
    [InlineData("2027-01", true)]
    [InlineData("2027-13", false)]
    [InlineData("enero", false)]
    [InlineData(null, false)]
    public void El_mes_va_como_yyyy_MM(string? text, bool ok) => Assert.Equal(ok, FeePeriod.TryParse(text, out _));

    [Fact]
    public void El_dia_limite_queda_dentro_del_mes()
    {
        FeePeriod.TryParse("2027-02", out var p);
        Assert.Equal(new DateOnly(2027, 2, 15), p.DueDate(15));
        Assert.Equal(new DateOnly(2027, 2, 28), p.DueDate(31));
    }
}

public class FeeRequirementsTests
{
    [Fact]
    public void Sin_presupuesto_y_descuadrado_da_los_dos_motivos()
    {
        // CU-1.02.01-01
        var complex = new Complex { Name = "C", Nit = "1", Address = "a", City = "c", FeeMethod = FeeMethod.Coefficient };
        var r = FeeContext.Requirements(complex, 40, 99.80m);
        Assert.False(r.Ready);
        Assert.Equal(["coeficientes-descuadrados", "falta-presupuesto"], r.Reasons.Select(x => x.Code));
        Assert.Equal("Los coeficientes suman 99,80 %. Deben quedar entre 99,99 % y 100,01 %.", r.Reasons[0].Message);
        Assert.Equal("Falta el presupuesto anual aprobado.", r.Reasons[1].Message);
        Assert.Equal(["estructura", "datos-del-conjunto"], r.Reasons.Select(x => x.Fix));
    }

    [Fact]
    public void Cuota_fija_no_mira_coeficientes()
    {
        var complex = new Complex { Name = "C", Nit = "1", Address = "a", City = "c", FeeMethod = FeeMethod.Fixed, FixedMonthlyFee = 500_000 };
        Assert.True(FeeContext.Requirements(complex, 10, 0).Ready);
        Assert.Equal("sin-unidades", FeeContext.Requirements(complex, 0, 0).Reasons.Single().Code);
    }
}
