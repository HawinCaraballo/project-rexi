using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Finance;

// Cuotas extraordinarias (*Supuesto*, openspec/changes/cuota-extraordinaria): la administración define nombre, valor, reparto
// y fecha; al generar la cuota del mes de esa fecha, cada unidad recibe su parte en la línea «Extraordinaria».

/// <summary>Estado que ve la administración. «Cobrada» se deduce de que todas las cuotas que la incluyen ya se enviaron.</summary>
public enum ExtraordinaryFeeStatus
{
    Active,
    Charged,
    Cancelled,
}

/// <summary>Línea de la cuota con el nombre de la extraordinaria que la origina.</summary>
public sealed record ExtraordinaryItemDto(string Name, decimal Amount);

/// <summary>
/// Cuota extraordinaria con su reparto. <c>Amount</c> es el total (por coeficiente) o el valor por unidad (fijo);
/// <c>TotalAmount</c> es la suma de las partes. <c>CanEdit</c>: aún no está en ninguna cuota. <c>CanCancel</c>: ninguna cuota enviada la incluye.
/// </summary>
public sealed record ExtraordinaryFeeDto(
    Guid Id, string Name, string? Reason, string? ActReference, DateOnly ChargeDate, string Period,
    ExtraordinarySplit Split, decimal Amount, decimal TotalAmount, int Units,
    ExtraordinaryFeeStatus Status, string? CancelReason, bool CanEdit, bool CanCancel);

/// <summary>Lo que se escribe al crear o editar.</summary>
public sealed record ExtraordinaryFeeInput(string Name, string? Reason, string? ActReference, DateOnly ChargeDate, ExtraordinarySplit Split, decimal Amount);

public static class ExtraordinaryErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esa cuota extraordinaria no existe.");
    public static readonly Error NoUnits = new(ErrorKind.Conflict, "Aún no se puede repartir", "Faltan las torres y unidades del conjunto.");
    public static readonly Error NoCoefficients = new(ErrorKind.Conflict, "Aún no se puede repartir por coeficiente", "Las unidades no tienen coeficiente. Corrígelo en la estructura o reparte un valor fijo por unidad.");
    public static readonly Error PeriodHasFees = new(ErrorKind.Conflict, "Ese mes ya tiene cuotas generadas", "Elige una fecha de un mes sin cuotas, o anula el borrador de ese mes.");
    public static readonly Error InFees = new(ErrorKind.Conflict, "Ya está en una cuota", "Esta extraordinaria ya está en las cuotas del mes. Anula el borrador o cancélala.");
    public static readonly Error AlreadyCharged = new(ErrorKind.Conflict, "Ya se cobró", "Esta extraordinaria ya está en cuotas enviadas y no se puede cambiar ni cancelar.");
    public static readonly Error AlreadyCancelled = new(ErrorKind.Conflict, "Ya está cancelada");
}

public sealed class ExtraordinaryFeeInputValidator : AbstractValidator<ExtraordinaryFeeInput>
{
    public ExtraordinaryFeeInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Escribe el nombre").MaximumLength(120);
        RuleFor(x => x.Reason).MaximumLength(500);
        RuleFor(x => x.ActReference).MaximumLength(120);
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Escribe un valor mayor que cero");
        RuleFor(x => x.Split).IsInEnum();
    }
}

/// <summary>Reglas que comparten crear y editar: reparto entre las unidades y fecha del mes.</summary>
internal static class ExtraordinaryRules
{
    public static DateOnly Today(TimeProvider clock) => ColombiaDate.Of(clock.GetUtcNow());

    public static void Validate(ExtraordinaryFeeInput input)
    {
        var result = new ExtraordinaryFeeInputValidator().Validate(input);
        if (result.IsValid) return;
        throw new ValidationException(result.Errors
            .GroupBy(e => char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
    }

    public static ValidationException PastDate() =>
        new(new Dictionary<string, string[]> { ["chargeDate"] = ["Elige una fecha de hoy en adelante"] });

    /// <summary>Partes por unidad según el reparto; falla si no hay unidades o, por coeficiente, si no hay coeficientes.</summary>
    public static Result<IReadOnlyDictionary<Guid, decimal>> Allocate(ExtraordinaryFeeInput input, IReadOnlyList<Rexi.Domain.Residential.Unit> units)
    {
        if (units.Count == 0) return Result.Failure<IReadOnlyDictionary<Guid, decimal>>(ExtraordinaryErrors.NoUnits);
        if (input.Split == ExtraordinarySplit.FixedPerUnit)
            return Result.Success(ExtraordinaryDistribution.Fixed(input.Amount, units.Select(u => u.Id).ToList()));
        var shares = ExtraordinaryDistribution.ByCoefficient(input.Amount, units.Select(u => (u.Id, u.TotalCoefficient)).ToList());
        return shares.Count == 0
            ? Result.Failure<IReadOnlyDictionary<Guid, decimal>>(ExtraordinaryErrors.NoCoefficients)
            : Result.Success(shares);
    }

    public static ExtraordinaryFeeDto Describe(ExtraordinaryCharge c, IReadOnlyList<ExtraordinaryChargeShare> shares, IReadOnlyDictionary<Guid, FeeStatus> feeStatus)
    {
        var sent = shares.Count(s => s.FeeId is { } id && feeStatus.GetValueOrDefault(id) == FeeStatus.Sent);
        var inFee = shares.Count(s => s.FeeId is not null);
        var cancelled = c.Status == ExtraordinaryChargeStatus.Cancelled;
        var status = cancelled ? ExtraordinaryFeeStatus.Cancelled
            : shares.Count > 0 && sent == shares.Count ? ExtraordinaryFeeStatus.Charged
            : ExtraordinaryFeeStatus.Active;
        return new ExtraordinaryFeeDto(
            c.Id, c.Name, c.Reason, c.ActReference, c.ChargeDate, c.Period, c.Split, c.Amount, shares.Sum(s => s.Amount), shares.Count,
            status, c.CancelReason, !cancelled && inFee == 0, !cancelled && sent == 0);
    }

    public static async Task<IReadOnlyDictionary<Guid, FeeStatus>> FeeStatusesAsync(IFinanceRepository finance, IEnumerable<ExtraordinaryChargeShare> shares, CancellationToken ct)
    {
        var ids = shares.Where(s => s.FeeId is not null).Select(s => s.FeeId!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, FeeStatus>();
        return (await finance.GetFeesByIdsAsync(ids, ct)).ToDictionary(f => f.Id, f => f.Status);
    }

    public static IEnumerable<ExtraordinaryChargeShare> NewShares(Guid chargeId, IReadOnlyDictionary<Guid, decimal> amounts, DateTimeOffset now) =>
        amounts.Select(a => new ExtraordinaryChargeShare { ChargeId = chargeId, UnitId = a.Key, Amount = a.Value, CreatedAt = now });
}

/// <summary>Crea una extraordinaria y guarda la parte de cada unidad. No se puede crear en un mes que ya tiene cuotas.</summary>
public sealed record CreateExtraordinaryFeeCommand(Guid ComplexId, ExtraordinaryFeeInput Input) : IRequest<Result<ExtraordinaryFeeDto>>;

public sealed class CreateExtraordinaryFeeHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateExtraordinaryFeeCommand, Result<ExtraordinaryFeeDto>>
{
    public async Task<Result<ExtraordinaryFeeDto>> Handle(CreateExtraordinaryFeeCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ExtraordinaryFeeDto>(loaded.Error!);
        var input = request.Input;
        ExtraordinaryRules.Validate(input);
        if (input.ChargeDate < ExtraordinaryRules.Today(clock)) throw ExtraordinaryRules.PastDate();

        var period = new FeePeriod(input.ChargeDate.Year, input.ChargeDate.Month);
        if ((await finance.GetFeesAsync(request.ComplexId, period.ToString(), false, ct)).Count > 0)
            return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.PeriodHasFees);

        var allocated = ExtraordinaryRules.Allocate(input, await repo.GetUnitEntitiesAsync(request.ComplexId, ct));
        if (allocated.IsFailure) return Result.Failure<ExtraordinaryFeeDto>(allocated.Error!);

        var now = clock.GetUtcNow();
        var charge = new ExtraordinaryCharge
        {
            ComplexId = request.ComplexId,
            Name = input.Name.Trim(),
            Reason = string.IsNullOrWhiteSpace(input.Reason) ? null : input.Reason.Trim(),
            ActReference = string.IsNullOrWhiteSpace(input.ActReference) ? null : input.ActReference.Trim(),
            ChargeDate = input.ChargeDate,
            Split = input.Split,
            Amount = Math.Round(input.Amount, 0, MidpointRounding.AwayFromZero),
            CreatedAt = now,
        };
        var shares = ExtraordinaryRules.NewShares(charge.Id, allocated.Value!, now).ToList();
        finance.AddExtraordinaryCharge(charge, shares);
        await finance.SaveChangesAsync(ct);
        return Result.Success(ExtraordinaryRules.Describe(charge, shares, new Dictionary<Guid, FeeStatus>()));
    }
}

/// <summary>Edita una extraordinaria que aún no está en ninguna cuota y recalcula el reparto.</summary>
public sealed record UpdateExtraordinaryFeeCommand(Guid ComplexId, Guid Id, ExtraordinaryFeeInput Input) : IRequest<Result<ExtraordinaryFeeDto>>;

public sealed class UpdateExtraordinaryFeeHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UpdateExtraordinaryFeeCommand, Result<ExtraordinaryFeeDto>>
{
    public async Task<Result<ExtraordinaryFeeDto>> Handle(UpdateExtraordinaryFeeCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ExtraordinaryFeeDto>(loaded.Error!);
        var charge = await finance.GetExtraordinaryChargeAsync(request.ComplexId, request.Id, ct);
        if (charge is null) return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.NotFound);
        if (charge.Status == ExtraordinaryChargeStatus.Cancelled) return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.AlreadyCancelled);

        var input = request.Input;
        ExtraordinaryRules.Validate(input);
        var oldShares = await finance.GetSharesOfChargesAsync([charge.Id], ct);
        if (oldShares.Any(s => s.FeeId is not null))
        {
            var statuses = await ExtraordinaryRules.FeeStatusesAsync(finance, oldShares, ct);
            return Result.Failure<ExtraordinaryFeeDto>(oldShares.Any(s => s.FeeId is { } id && statuses.GetValueOrDefault(id) == FeeStatus.Sent)
                ? ExtraordinaryErrors.AlreadyCharged : ExtraordinaryErrors.InFees);
        }

        if (input.ChargeDate != charge.ChargeDate)
        {
            if (input.ChargeDate < ExtraordinaryRules.Today(clock)) throw ExtraordinaryRules.PastDate();
            var period = new FeePeriod(input.ChargeDate.Year, input.ChargeDate.Month);
            if ((await finance.GetFeesAsync(request.ComplexId, period.ToString(), false, ct)).Count > 0)
                return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.PeriodHasFees);
        }

        var allocated = ExtraordinaryRules.Allocate(input, await repo.GetUnitEntitiesAsync(request.ComplexId, ct));
        if (allocated.IsFailure) return Result.Failure<ExtraordinaryFeeDto>(allocated.Error!);

        var now = clock.GetUtcNow();
        charge.Name = input.Name.Trim();
        charge.Reason = string.IsNullOrWhiteSpace(input.Reason) ? null : input.Reason.Trim();
        charge.ActReference = string.IsNullOrWhiteSpace(input.ActReference) ? null : input.ActReference.Trim();
        charge.ChargeDate = input.ChargeDate;
        charge.Split = input.Split;
        charge.Amount = Math.Round(input.Amount, 0, MidpointRounding.AwayFromZero);
        charge.UpdatedAt = now;
        finance.RemoveExtraordinaryShares(oldShares);
        var shares = ExtraordinaryRules.NewShares(charge.Id, allocated.Value!, now).ToList();
        finance.AddExtraordinaryShares(shares);
        await finance.SaveChangesAsync(ct);
        return Result.Success(ExtraordinaryRules.Describe(charge, shares, new Dictionary<Guid, FeeStatus>()));
    }
}

/// <summary>
/// Cancela una extraordinaria que ninguna cuota enviada incluye. Las cuotas en borrador que la tenían se recalculan sin ella
/// (un total ajustado a mano se respeta; se descuenta solo del cálculo).
/// </summary>
public sealed record CancelExtraordinaryFeeCommand(Guid ComplexId, Guid Id, string? Reason) : IRequest<Result<ExtraordinaryFeeDto>>;

public sealed class CancelExtraordinaryFeeValidator : AbstractValidator<CancelExtraordinaryFeeCommand>
{
    public CancelExtraordinaryFeeValidator() => RuleFor(x => x.Reason).MaximumLength(200);
}

public sealed class CancelExtraordinaryFeeHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CancelExtraordinaryFeeCommand, Result<ExtraordinaryFeeDto>>
{
    public async Task<Result<ExtraordinaryFeeDto>> Handle(CancelExtraordinaryFeeCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ExtraordinaryFeeDto>(loaded.Error!);
        var charge = await finance.GetExtraordinaryChargeAsync(request.ComplexId, request.Id, ct);
        if (charge is null) return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.NotFound);
        if (charge.Status == ExtraordinaryChargeStatus.Cancelled) return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.AlreadyCancelled);

        var shares = await finance.GetSharesOfChargesAsync([charge.Id], ct);
        var fees = (await finance.GetFeesByIdsAsync(shares.Where(s => s.FeeId is not null).Select(s => s.FeeId!.Value), ct)).ToDictionary(f => f.Id);
        if (fees.Values.Any(f => f.Status == FeeStatus.Sent)) return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.AlreadyCharged);

        foreach (var share in shares.Where(s => s.FeeId is not null))
        {
            if (fees.TryGetValue(share.FeeId!.Value, out var fee) && fee.Status == FeeStatus.Draft)
            {
                fee.ExtraordinaryAmount -= share.Amount;
                fee.CalculatedTotal -= share.Amount;
                if (!fee.IsAdjusted) fee.Total -= share.Amount;
            }
            share.FeeId = null;
        }
        var now = clock.GetUtcNow();
        charge.Cancel(request.Reason, now);
        charge.UpdatedAt = now;
        await finance.SaveChangesAsync(ct);
        return Result.Success(ExtraordinaryRules.Describe(charge, shares, new Dictionary<Guid, FeeStatus>()));
    }
}

/// <summary>Las extraordinarias del conjunto, la más reciente primero.</summary>
public sealed record ListExtraordinaryFeesQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<ExtraordinaryFeeDto>>>;

public sealed class ListExtraordinaryFeesHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user)
    : IRequestHandler<ListExtraordinaryFeesQuery, Result<IReadOnlyList<ExtraordinaryFeeDto>>>
{
    public async Task<Result<IReadOnlyList<ExtraordinaryFeeDto>>> Handle(ListExtraordinaryFeesQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<ExtraordinaryFeeDto>>(loaded.Error!);
        var charges = await finance.GetExtraordinaryChargesAsync(request.ComplexId, ct);
        var shares = (await finance.GetSharesOfChargesAsync(charges.Select(c => c.Id), ct)).ToLookup(s => s.ChargeId);
        var statuses = await ExtraordinaryRules.FeeStatusesAsync(finance, shares.SelectMany(g => g), ct);
        return Result.Success<IReadOnlyList<ExtraordinaryFeeDto>>(
            charges.Select(c => ExtraordinaryRules.Describe(c, shares[c.Id].ToList(), statuses)).ToList());
    }
}

public sealed record GetExtraordinaryFeeQuery(Guid ComplexId, Guid Id) : IRequest<Result<ExtraordinaryFeeDto>>;

public sealed class GetExtraordinaryFeeHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user)
    : IRequestHandler<GetExtraordinaryFeeQuery, Result<ExtraordinaryFeeDto>>
{
    public async Task<Result<ExtraordinaryFeeDto>> Handle(GetExtraordinaryFeeQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ExtraordinaryFeeDto>(loaded.Error!);
        var charge = await finance.GetExtraordinaryChargeAsync(request.ComplexId, request.Id, ct);
        if (charge is null) return Result.Failure<ExtraordinaryFeeDto>(ExtraordinaryErrors.NotFound);
        var shares = await finance.GetSharesOfChargesAsync([charge.Id], ct);
        return Result.Success(ExtraordinaryRules.Describe(charge, shares, await ExtraordinaryRules.FeeStatusesAsync(finance, shares, ct)));
    }
}

/// <summary>Nombres de las extraordinarias que tiene cada cuota, para el detalle, Mi cuenta y el estado de cuenta.</summary>
public static class ExtraordinaryItems
{
    public static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ExtraordinaryItemDto>>> ForFeesAsync(
        IFinanceRepository finance, IEnumerable<Guid> feeIds, CancellationToken ct) =>
        (await finance.GetSharesByFeeIdsAsync(feeIds, ct))
            .GroupBy(x => x.Share.FeeId!.Value)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ExtraordinaryItemDto>)g.OrderBy(x => x.ChargeName).Select(x => new ExtraordinaryItemDto(x.ChargeName, x.Share.Amount)).ToList());

    public static async Task<AccountDto> AttachAsync(IFinanceRepository finance, AccountDto account, CancellationToken ct)
    {
        var withExtra = account.Fees.Where(f => f.Extraordinary > 0).Select(f => f.Id).ToList();
        if (withExtra.Count == 0) return account;
        var items = await ForFeesAsync(finance, withExtra, ct);
        return account with { Fees = account.Fees.Select(f => items.TryGetValue(f.Id, out var i) ? f with { ExtraordinaryItems = i } : f).ToList() };
    }
}
