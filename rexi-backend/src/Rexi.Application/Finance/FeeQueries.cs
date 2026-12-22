using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.Application.Finance;

/// <summary>Lo que comparten la vista previa y generar: el conjunto, sus unidades con la torre y las cuotas del mes.</summary>
public static class FeeContext
{
    public static FeeRequirementsDto Requirements(Complex complex, int units, decimal coefficientSum)
    {
        var reasons = new List<FeeRequirementDto>();
        if (units == 0)
            reasons.Add(new("sin-unidades", "Faltan las torres y unidades.", "importar"));
        if (complex.FeeMethod == FeeMethod.Coefficient)
        {
            if (units > 0 && !Coefficients.IsBalanced(coefficientSum))
                reasons.Add(new(ResidentialErrors.UnbalancedCode,
                    $"Los coeficientes suman {ResidentialErrors.Percent(coefficientSum)}. Deben quedar entre 99,99 % y 100,01 %.", "estructura"));
            if (complex.AnnualBudget is null or <= 0)
                reasons.Add(new("falta-presupuesto", "Falta el presupuesto anual aprobado.", "datos-del-conjunto"));
        }
        else if (complex.FixedMonthlyFee is null or <= 0)
            reasons.Add(new("falta-cuota-fija", "Falta el valor de la cuota mensual.", "datos-del-conjunto"));
        return new FeeRequirementsDto(reasons.Count == 0, reasons);
    }

    public static async Task<Result<(Complex Complex, IReadOnlyList<(Unit Unit, string Tower)> Units)>> LoadReadyAsync(
        IResidentialRepository repo, ICurrentUser user, Guid complexId, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, complexId, ct);
        if (loaded.IsFailure) return Result.Failure<(Complex, IReadOnlyList<(Unit, string)>)>(loaded.Error!);
        var complex = loaded.Value!;
        var towers = (await repo.GetTowerEntitiesAsync(complexId, ct)).ToDictionary(t => t.Id, t => t.Name);
        var units = (await repo.GetUnitEntitiesAsync(complexId, ct))
            .Select(u => (Unit: u, Tower: towers.GetValueOrDefault(u.TowerId, "")))
            .OrderBy(x => x.Tower, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Unit.Number.PadLeft(10, '0'))
            .ToList();
        var requirements = Requirements(complex, units.Count, units.Sum(x => x.Unit.TotalCoefficient));
        if (!requirements.Ready) return Result.Failure<(Complex, IReadOnlyList<(Unit, string)>)>(FeeErrors.Blocked(requirements.Reasons));
        return Result.Success<(Complex, IReadOnlyList<(Unit, string)>)>((complex, units));
    }

    public static DateOnly DueDateFor(Complex complex, FeePeriod period, DateOnly? requested) =>
        requested ?? period.DueDate(complex.PaymentDeadlineDay);

    public static IRuleBuilderOptions<T, string> ValidPeriod<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(p => FeePeriod.TryParse(p, out _)).WithMessage("Elige el mes");
}

/// <summary>CU-1.02.01: qué falta antes de generar.</summary>
public sealed record GetFeeRequirementsQuery(Guid ComplexId) : IRequest<Result<FeeRequirementsDto>>;

public sealed class GetFeeRequirementsHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<GetFeeRequirementsQuery, Result<FeeRequirementsDto>>
{
    public async Task<Result<FeeRequirementsDto>> Handle(GetFeeRequirementsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<FeeRequirementsDto>(loaded.Error!);
        var units = await repo.CountUnitsAsync(request.ComplexId, ct);
        var sum = await repo.CoefficientSumAsync(request.ComplexId, null, ct);
        return Result.Success(FeeContext.Requirements(loaded.Value!, units, sum));
    }
}

/// <summary>CU-1.02.02: vista previa del mes. No guarda nada.</summary>
public sealed record GetFeePreviewQuery(Guid ComplexId, string Period, DateOnly? DueDate) : IRequest<Result<FeePreviewDto>>;

public sealed class GetFeePreviewValidator : AbstractValidator<GetFeePreviewQuery>
{
    public GetFeePreviewValidator() => RuleFor(x => x.Period).ValidPeriod();
}

public sealed class GetFeePreviewHandler(IResidentialRepository repo, IFinanceRepository finance, Rexi.Application.Fines.IFineRepository fines, Rexi.Application.Bookings.IBookingRepository bookings, ILateInterestLimits limits, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetFeePreviewQuery, Result<FeePreviewDto>>
{
    public async Task<Result<FeePreviewDto>> Handle(GetFeePreviewQuery request, CancellationToken ct)
    {
        var ready = await FeeContext.LoadReadyAsync(repo, user, request.ComplexId, ct);
        if (ready.IsFailure) return Result.Failure<FeePreviewDto>(ready.Error!);
        var (complex, units) = ready.Value;
        FeePeriod.TryParse(request.Period, out var period);
        var existing = await finance.GetFeesAsync(complex.Id, period.ToString(), false, ct);
        var generated = existing.Select(f => f.UnitId).ToHashSet();
        var owners = await repo.GetOwnerNamesAsync(complex.Id, ct);
        var extraordinary = (await finance.GetPendingSharesAsync(complex.Id, period, ct))
            .GroupBy(x => x.Share.UnitId).ToDictionary(g => g.Key, g => g.Sum(x => x.Share.Amount));
        var fineLines = await Rexi.Application.Fines.FineBilling.ForComplexAsync(fines, complex.Id, clock.GetUtcNow(), settle: false, ct);

        var zoneLines = await Rexi.Application.Bookings.ZoneFeeBilling.ForComplexAsync(bookings, complex.Id, clock.GetUtcNow(), ct);

        var interest = await LateInterestBilling.ForComplexAsync(finance, complex.Id, ColombiaDate.Of(clock.GetUtcNow()), limits.MaxMonthlyPercent, ct);
        var rows = units.Where(x => !generated.Contains(x.Unit.Id)).Select(x =>
        {
            var a = FeeCalculator.For(complex, x.Unit, extraordinary.GetValueOrDefault(x.Unit.Id), fineLines[x.Unit.Id].Sum(f => f.Amount ?? 0), zoneLines[x.Unit.Id].Sum(b => b.FeeAmount),
                interest.GetValueOrDefault(x.Unit.Id, []).Sum(i => i.Segment.Amount));
            return new FeePreviewRowDto(x.Unit.Id, x.Tower, x.Unit.Number, a.Base, a.Parking, a.Storage, a.Extraordinary, a.LateInterest, a.CreditApplied, a.Total, owners.GetValueOrDefault(x.Unit.Id), a.Fine, a.ZoneFee);
        }).ToList();

        return Result.Success(new FeePreviewDto(
            period.ToString(), FeeContext.DueDateFor(complex, period, request.DueDate), units.Count, generated.Count,
            existing.Count == 0 ? null : existing.Any(f => f.Status == FeeStatus.Sent) ? FeeStatus.Sent : FeeStatus.Draft,
            rows, rows.Sum(r => r.Total), rows.Count(r => r.LateInterest > 0)));
    }
}

/// <summary>Cuotas de un mes, con su unidad (para revisar el borrador y, después, el estado de cuenta).</summary>
public sealed record ListFeesQuery(Guid ComplexId, string Period) : IRequest<Result<IReadOnlyList<FeeDto>>>;

public sealed class ListFeesValidator : AbstractValidator<ListFeesQuery>
{
    public ListFeesValidator() => RuleFor(x => x.Period).ValidPeriod();
}

public sealed class ListFeesHandler(IResidentialRepository repo, IFinanceRepository finance, Rexi.Application.Fines.IFineRepository fines, Rexi.Application.Bookings.IBookingRepository bookings, ICurrentUser user)
    : IRequestHandler<ListFeesQuery, Result<IReadOnlyList<FeeDto>>>
{
    public async Task<Result<IReadOnlyList<FeeDto>>> Handle(ListFeesQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<FeeDto>>(loaded.Error!);
        FeePeriod.TryParse(request.Period, out var period);
        var towers = (await repo.GetTowerEntitiesAsync(request.ComplexId, ct)).ToDictionary(t => t.Id, t => t.Name);
        var units = (await repo.GetUnitEntitiesAsync(request.ComplexId, ct)).ToDictionary(u => u.Id);
        var fees = await finance.GetFeesAsync(request.ComplexId, period.ToString(), false, ct);
        var items = await ExtraordinaryItems.ForFeesAsync(finance, fees.Where(f => f.ExtraordinaryAmount > 0).Select(f => f.Id), ct);
        var fineItems = await Rexi.Application.Fines.FineBilling.ItemsForFeesAsync(fines, fees.Where(f => f.FineAmount > 0).Select(f => f.Id), ct);
        var zoneItems = await Rexi.Application.Bookings.ZoneFeeBilling.ItemsForFeesAsync(bookings, fees.Where(f => f.ZoneFeeAmount > 0).Select(f => f.Id), ct);
        return Result.Success<IReadOnlyList<FeeDto>>(fees
            .Select(f =>
            {
                var u = units.GetValueOrDefault(f.UnitId);
                return new FeeDto(f.Id, f.UnitId, u is null ? "" : towers.GetValueOrDefault(u.TowerId, ""), u?.Number ?? "", f.Period, f.DueDate,
                    f.BaseAmount, f.ParkingAmount, f.StorageAmount, f.ExtraordinaryAmount, f.LateInterest, f.CreditApplied,
                    f.CalculatedTotal, f.Total, f.IsAdjusted, f.AdjustmentReason, f.Status, items.GetValueOrDefault(f.Id), f.FineAmount, fineItems.GetValueOrDefault(f.Id), f.ZoneFeeAmount, zoneItems.GetValueOrDefault(f.Id));
            })
            .OrderBy(f => f.TowerName, StringComparer.CurrentCultureIgnoreCase).ThenBy(f => f.Number.PadLeft(10, '0'))
            .ToList());
    }
}
