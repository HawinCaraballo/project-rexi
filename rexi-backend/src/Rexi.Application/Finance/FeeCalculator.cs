using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.Application.Finance;

/// <summary>Valores de la cuota de una unidad, antes del ajuste a mano.</summary>
public sealed record FeeAmounts(decimal Base, decimal Parking, decimal Storage, decimal Extraordinary, decimal LateInterest, decimal CreditApplied, decimal Fine = 0, decimal ZoneFee = 0)
{
    public decimal Total => Base + Parking + Storage + Extraordinary + Fine + ZoneFee + LateInterest - CreditApplied;
}

/// <summary>
/// Cálculo de la cuota (E02 › CU-1.02.02; F2 › Reglas del cálculo, PRD §4.3).
/// Por coeficiente: (coeficiente de la unidad + del parqueadero + del depósito) × presupuesto anual ÷ 12.
/// Cuota fija: el mismo valor para todas. Se redondea al peso.
/// La extraordinaria llega ya repartida por unidad (<see cref="ExtraordinaryCharge"/>) y el interés de mora ya calculado
/// (<see cref="LateInterestBilling"/>); el saldo a favor va en 0 por ahora.
/// </summary>
public static class FeeCalculator
{
    public static FeeAmounts For(Complex complex, Unit unit, decimal extraordinary = 0, decimal fine = 0, decimal zoneFee = 0, decimal lateInterest = 0)
    {
        if (complex.FeeMethod == FeeMethod.Fixed)
            return new FeeAmounts(Pesos(complex.FixedMonthlyFee ?? 0), 0, 0, extraordinary, lateInterest, 0, fine, zoneFee);

        var monthly = (complex.AnnualBudget ?? 0) / 12m;
        return new FeeAmounts(
            Pesos((unit.Coefficient ?? 0) / 100m * monthly),
            Pesos(unit.ParkingCoefficient / 100m * monthly),
            Pesos(unit.StorageCoefficient / 100m * monthly),
            extraordinary, lateInterest, 0, fine, zoneFee);
    }

    public static decimal Pesos(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
}
