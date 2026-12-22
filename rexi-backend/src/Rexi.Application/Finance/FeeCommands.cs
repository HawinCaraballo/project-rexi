using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Finance;

/// <summary>
/// CU-1.02.04: genera las cuotas del mes como borrador. Solo crea las de las unidades que aún no tienen;
/// repetir la llamada no duplica (idempotente). Los ajustes a mano (CU-1.02.03) viajan aquí, con su motivo.
/// </summary>
public sealed record GenerateFeesCommand(Guid ComplexId, string Period, DateOnly? DueDate, IReadOnlyList<FeeAdjustment>? Adjustments)
    : IRequest<Result<GenerateFeesResultDto>>;

public sealed class GenerateFeesValidator : AbstractValidator<GenerateFeesCommand>
{
    public GenerateFeesValidator()
    {
        RuleFor(x => x.Period).ValidPeriod();
        RuleForEach(x => x.Adjustments).ChildRules(a =>
        {
            a.RuleFor(x => x.Total).GreaterThan(0).WithMessage("Escribe el nuevo total");
            a.RuleFor(x => x.Reason).NotEmpty().WithMessage("Escribe el motivo del ajuste").MaximumLength(200);
        });
        RuleFor(x => x.Adjustments)
            .Must(a => a is null || a.Select(x => x.UnitId).Distinct().Count() == a.Count)
            .WithMessage("Cada unidad se ajusta una sola vez");
    }
}

public sealed class GenerateFeesHandler(IResidentialRepository repo, IFinanceRepository finance, Rexi.Application.Fines.IFineRepository fines, Rexi.Application.Bookings.IBookingRepository bookings, ILateInterestLimits limits, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GenerateFeesCommand, Result<GenerateFeesResultDto>>
{
    public async Task<Result<GenerateFeesResultDto>> Handle(GenerateFeesCommand request, CancellationToken ct)
    {
        var ready = await FeeContext.LoadReadyAsync(repo, user, request.ComplexId, ct);
        if (ready.IsFailure) return Result.Failure<GenerateFeesResultDto>(ready.Error!);
        var (complex, units) = ready.Value;
        FeePeriod.TryParse(request.Period, out var period);
        var dueDate = FeeContext.DueDateFor(complex, period, request.DueDate);

        var existing = await finance.GetFeesAsync(complex.Id, period.ToString(), false, ct);
        var generated = existing.Select(f => f.UnitId).ToHashSet();
        var adjustments = (request.Adjustments ?? []).ToDictionary(a => a.UnitId);
        var known = units.Select(x => x.Unit.Id).ToHashSet();
        if (adjustments.Keys.Any(id => !known.Contains(id)))
            throw new ValidationException(new Dictionary<string, string[]> { ["adjustments"] = ["Ese ajuste es de una unidad que no está en el conjunto"] });

        var now = clock.GetUtcNow();
        // Partes de cuotas extraordinarias de este mes que ninguna cuota ha tomado (cada una en la cuota de su unidad).
        var pending = (await finance.GetPendingSharesAsync(complex.Id, period, ct)).ToLookup(x => x.Share.UnitId);
        // Multas firmes sin cobrar: se ligan a la cuota de su unidad en la misma transacción que el borrador.
        var fineLines = await Rexi.Application.Fines.FineBilling.ForComplexAsync(fines, complex.Id, now, settle: true, ct);
        // Canon de reservas realizadas sin cobrar: también se liga a la cuota de su unidad.
        var zoneLines = await Rexi.Application.Bookings.ZoneFeeBilling.ForComplexAsync(bookings, complex.Id, now, ct);
        // Interés de mora corrido hasta hoy y sin cobrar: cada tramo queda ligado a la cuota que lo cobra.
        var interest = await LateInterestBilling.ForComplexAsync(finance, complex.Id, ColombiaDate.Of(now), limits.MaxMonthlyPercent, ct);
        var interestLines = new List<LateInterestLine>();
        var created = units.Where(x => !generated.Contains(x.Unit.Id)).Select(x =>
        {
            var unitFines = fineLines[x.Unit.Id].ToList();
            var unitBookings = zoneLines[x.Unit.Id].ToList();
            var unitShares = pending[x.Unit.Id].Select(p => p.Share).ToList();
            var unitInterest = interest.GetValueOrDefault(x.Unit.Id, []);
            var a = FeeCalculator.For(complex, x.Unit, unitShares.Sum(s => s.Amount), unitFines.Sum(fn => fn.Amount ?? 0), unitBookings.Sum(b => b.FeeAmount), unitInterest.Sum(i => i.Segment.Amount));
            var adjustment = adjustments.GetValueOrDefault(x.Unit.Id);
            var fee = new Fee
            {
                ComplexId = complex.Id,
                UnitId = x.Unit.Id,
                Period = period.ToString(),
                DueDate = dueDate,
                BaseAmount = a.Base,
                ParkingAmount = a.Parking,
                StorageAmount = a.Storage,
                ExtraordinaryAmount = a.Extraordinary,
                FineAmount = a.Fine,
                ZoneFeeAmount = a.ZoneFee,
                LateInterest = a.LateInterest,
                CreditApplied = a.CreditApplied,
                CalculatedTotal = a.Total,
                AdjustmentReason = adjustment?.Reason.Trim(),
                Total = adjustment is null ? a.Total : FeeCalculator.Pesos(adjustment.Total),
                Status = FeeStatus.Draft,
                CreatedAt = now,
            };
            foreach (var share in unitShares) share.FeeId = fee.Id;
            foreach (var fine in unitFines) fine.Attach(fee.Id);
            foreach (var booking in unitBookings) booking.FeeId = fee.Id;
            interestLines.AddRange(unitInterest.Select(i => LateInterestBilling.Line(fee, i.Source, i.Segment)));
            return fee;
        }).ToList();

        if (created.Count > 0)
        {
            finance.AddFees(created);
            finance.AddLateInterestLines(interestLines);
            await finance.SaveChangesAsync(ct);
        }

        return Result.Success(new GenerateFeesResultDto(
            period.ToString(), dueDate, created.Count, generated.Count, created.Count(f => f.IsAdjusted), created.Sum(f => f.Total),
            existing.Any(f => f.Status == FeeStatus.Sent) ? FeeStatus.Sent : FeeStatus.Draft));
    }
}

/// <summary>«Anular borrador» y «Revisar y regenerar» (CU-1.02.04): anula las cuotas en borrador del mes. No se borran.</summary>
public sealed record VoidFeeDraftCommand(Guid ComplexId, string Period) : IRequest<Result<int>>;

public sealed class VoidFeeDraftValidator : AbstractValidator<VoidFeeDraftCommand>
{
    public VoidFeeDraftValidator() => RuleFor(x => x.Period).ValidPeriod();
}

public sealed class VoidFeeDraftHandler(IResidentialRepository repo, IFinanceRepository finance, Rexi.Application.Fines.IFineRepository fines, Rexi.Application.Bookings.IBookingRepository bookings, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<VoidFeeDraftCommand, Result<int>>
{
    public async Task<Result<int>> Handle(VoidFeeDraftCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<int>(loaded.Error!);
        FeePeriod.TryParse(request.Period, out var period);
        var drafts = (await finance.GetFeesAsync(request.ComplexId, period.ToString(), false, ct)).Where(f => f.Status == FeeStatus.Draft).ToList();
        if (drafts.Count == 0) return Result.Failure<int>(FeeErrors.NoDraft);
        var now = clock.GetUtcNow();
        // Las extraordinarias que esas cuotas tomaron quedan libres para la cuota que se regenere.
        foreach (var (share, _) in await finance.GetSharesByFeeIdsAsync(drafts.Select(f => f.Id), ct)) share.FeeId = null;
        await Rexi.Application.Fines.FineBilling.ReleaseAsync(fines, drafts.Select(f => f.Id), now, ct);
        await Rexi.Application.Bookings.ZoneFeeBilling.ReleaseAsync(bookings, drafts.Select(f => f.Id), ct);
        await finance.ReleaseLateInterestAsync(drafts.Select(f => f.Id), ct);
        foreach (var f in drafts)
        {
            f.Status = FeeStatus.Voided;
            f.VoidedAt = now;
        }
        await finance.SaveChangesAsync(ct);
        return Result.Success(drafts.Count);
    }
}
