using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Rules;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;

namespace Rexi.Application.Finance;

/// <summary>Estado de la cuenta del residente. «En validación» llega con los comprobantes (CU-1.02.07).</summary>
public enum AccountStatus
{
    Paid,
    Pending,
    Overdue,
    /// <summary>Hay un comprobante esperando a la administradora: los bloqueos por mora se suspenden.</summary>
    InValidation,
}

/// <summary>Último pago anulado, si nada pasó después (CU-1.02.10-03).</summary>
public sealed record VoidedPaymentDto(decimal Amount, DateOnly PaidOn, string Reason);

/// <summary>Último comprobante rechazado, si es lo último que pasó con sus comprobantes (CU-1.02.07-04).</summary>
public sealed record RejectedReceiptDto(decimal Amount, string Reason);

/// <summary>Cuota en Mi cuenta. <c>Pending</c> es lo que falta pagar; sin pagos registrados todavía, es el total.</summary>
public sealed record AccountFeeDto(
    Guid Id, string Period, DateOnly DueDate,
    decimal Base, decimal Parking, decimal Storage, decimal Extraordinary, decimal LateInterest, decimal CreditApplied,
    decimal Total, decimal Pending, bool Overdue, IReadOnlyList<ExtraordinaryItemDto>? ExtraordinaryItems = null,
    decimal Fine = 0, IReadOnlyList<Rexi.Application.Fines.FineItemDto>? FineItems = null,
    decimal ZoneFee = 0, IReadOnlyList<Rexi.Application.Bookings.ZoneFeeItemDto>? ZoneFeeItems = null,
    IReadOnlyList<LateInterestLineDto>? LateInterestItems = null);

/// <summary>
/// Lo que el residente ve de las reglas de mora en Mi cuenta (CU-1.02.06-03 y -04, CU-1.09.06). Solo las reglas que lo
/// afectan: bloquear reservas y bloquear visitantes (la nota en portería no se le muestra; el prototipo no la menciona).
/// <c>Rules</c>: las activas. <c>Blocked</c>: las que aplican hoy. <c>Suspended</c>: las que aplicarían, pero hay un
/// comprobante en validación. <c>Upcoming</c>: la unidad ya llegó al umbral y siguen en el aviso previo hasta <c>AppliesFrom</c>.
/// </summary>
public sealed record AccountArrearsDto(
    int OverdueToBlock, int NoticeDays, IReadOnlyList<string> Rules, IReadOnlyList<string> Blocked,
    IReadOnlyList<string> Suspended, IReadOnlyList<string> Upcoming, DateOnly? AppliesFrom);

/// <summary>
/// C2 Mi cuenta (CU-1.02.06). Solo cuotas enviadas: los borradores no los ve el residente.
/// <c>OnlinePayment</c>: hay una pasarela activa y el residente puede pagar en línea.
/// </summary>
public sealed record AccountDto(
    Guid UnitId, string TowerName, string Number, ResidentRelation Relation,
    AccountStatus Status, decimal BalanceDue, int OverdueCount, IReadOnlyList<AccountFeeDto> Fees,
    decimal ValidatingAmount, RejectedReceiptDto? LastRejected, decimal CreditBalance = 0, VoidedPaymentDto? LastVoided = null,
    AccountArrearsDto? Arrears = null, PendingLateInterestDto? PendingLateInterest = null, bool OnlinePayment = false);

/// <summary>
/// Cuenta de una unidad a partir de sus cuotas enviadas y sus pagos. Lo aplicado se reparte de la cuota más antigua
/// a la más reciente y lo que sobra es saldo a favor; lo que está en validación no cambia el saldo. Los anulados no cuentan.
/// </summary>
public static class AccountBuilder
{
    public static AccountDto Build(
        Guid unitId, string towerName, string number, ResidentRelation relation, IReadOnlyList<Fee> sent, IReadOnlyList<Payment> all, DateOnly today)
    {
        var payments = all.Where(p => p.Status != PaymentStatus.Voided).ToList();
        var available = payments.Where(p => p.Status == PaymentStatus.Applied).Sum(p => p.Amount);
        var pending = new Dictionary<Guid, decimal>();
        foreach (var f in sent.OrderBy(f => f.Period))
        {
            var paid = Math.Min(available, f.Total);
            available -= paid;
            pending[f.Id] = f.Total - paid;
        }
        var fees = sent
            .OrderByDescending(f => f.Period)
            .Select(f => new AccountFeeDto(
                f.Id, f.Period, f.DueDate, f.BaseAmount, f.ParkingAmount, f.StorageAmount, f.ExtraordinaryAmount, f.LateInterest, f.CreditApplied,
                f.Total, pending[f.Id], pending[f.Id] > 0 && f.DueDate < today, Fine: f.FineAmount, ZoneFee: f.ZoneFeeAmount))
            .ToList();
        var balance = fees.Sum(f => f.Pending);
        var overdue = fees.Count(f => f.Overdue);
        var validating = payments.Where(p => p.Status == PaymentStatus.InValidation).Sum(p => p.Amount);
        var status = validating > 0 ? AccountStatus.InValidation
            : overdue > 0 ? AccountStatus.Overdue
            : balance > 0 ? AccountStatus.Pending
            : AccountStatus.Paid;
        // El rechazo solo se muestra si es lo último que pasó con sus comprobantes (si volvió a subir, manda el nuevo).
        var last = payments.LastOrDefault(p => p.Origin == PaymentOrigin.ResidentReceipt);
        var rejected = last is { Status: PaymentStatus.Rejected } ? new RejectedReceiptDto(last.Amount, last.RejectionReason ?? "") : null;
        // La anulación se muestra mientras sea lo último que pasó con los pagos de la unidad.
        var voided = all.Where(p => p.VoidedAt is not null).MaxBy(p => p.VoidedAt);
        var lastVoided = voided is not null && payments.All(p => p.CreatedAt <= voided.VoidedAt!.Value)
            ? new VoidedPaymentDto(voided.Amount, voided.PaidOn, voided.VoidReason ?? "")
            : null;
        return new AccountDto(unitId, towerName, number, relation, status, balance, overdue, fees, validating, rejected, available, lastVoided);
    }
}

public static class AccountErrors
{
    public static readonly Error NoUnit = new(ErrorKind.NotFound, "Aún no tienes una unidad vinculada.");
}

/// <summary>Mi cuenta del residente que pregunta (propietario o arrendatario).</summary>
public sealed record GetMyAccountQuery : IRequest<Result<AccountDto>>;

public sealed class GetMyAccountHandler(
    IResidentialRepository repo, IFinanceRepository finance, Rexi.Application.Fines.IFineRepository fines, Rexi.Application.Bookings.IBookingRepository bookings, IRuleRepository rules, ILateInterestLimits limits, ICurrentUser user, TimeProvider clock,
    IPaymentGateway? gateway = null)
    : IRequestHandler<GetMyAccountQuery, Result<AccountDto>>
{
    /// <summary>Las fechas límite son días de Colombia (UTC−5, sin horario de verano).</summary>
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    public async Task<Result<AccountDto>> Handle(GetMyAccountQuery request, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return Result.Failure<AccountDto>(AccountErrors.NoUnit);
        var home = await repo.GetResidencyAsync(userId, ct);
        if (home is null) return Result.Failure<AccountDto>(AccountErrors.NoUnit);

        var today = DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Colombia).DateTime);
        var sent = await finance.GetSentFeesForUnitAsync(home.UnitId, ct);
        var payments = await finance.GetAllPaymentsForUnitAsync(home.UnitId, ct);
        var account = await ExtraordinaryItems.AttachAsync(finance, AccountBuilder.Build(home.UnitId, home.TowerName, home.Number, home.Relation, sent, payments, today), ct);
        account = await Rexi.Application.Fines.FineBilling.AttachAsync(fines, account, ct);
        account = await Rexi.Application.Bookings.ZoneFeeBilling.AttachAsync(bookings, account, ct);
        account = await LateInterestBilling.AttachAsync(finance, home.ComplexId, account, sent, payments, today, limits.MaxMonthlyPercent, ct);
        var arrears = await ArrearsBlocks.ForResidentAsync(rules, home.ComplexId, home.UnitId, account, today, ct);
        return Result.Success(account with { Arrears = arrears, OnlinePayment = gateway is not null });
    }
}

/// <summary>
/// CU-1.02.07: el residente (propietario o arrendatario) sube el comprobante. Queda «en validación», no cambia el saldo
/// y suspende los bloqueos por mora hasta que la administradora lo valide o lo rechace. Queda a nombre de quien lo reportó.
/// <c>FeeId</c> null es «Varias cuotas»: se reparte de la más antigua a la más reciente entre las pendientes.
/// </summary>
public sealed record SubmitReceiptCommand(Stream File, string Extension, string FileName, string ContentType, decimal Amount, DateOnly? PaidOn, Guid? FeeId)
    : IRequest<Result<AccountDto>>;

public sealed class SubmitReceiptValidator : AbstractValidator<SubmitReceiptCommand>
{
    public SubmitReceiptValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Escribe el monto que pagaste");
        RuleFor(x => x.PaidOn).NotNull().WithMessage("Elige la fecha del pago");
    }
}

public static class ReceiptUploadErrors
{
    public static readonly Error FeeNotFound = new(ErrorKind.Validation, "Esa cuota no es de tu unidad o ya está pagada.");
    public static readonly Error NothingPending = new(ErrorKind.Validation, "No tienes cuotas pendientes por pagar.");
}

public sealed class SubmitReceiptHandler(
    IResidentialRepository repo, IFinanceRepository finance, IIdentityService identity, IStorageService storage, ICurrentUser user, TimeProvider clock, ISender sender)
    : IRequestHandler<SubmitReceiptCommand, Result<AccountDto>>
{
    public async Task<Result<AccountDto>> Handle(SubmitReceiptCommand request, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return Result.Failure<AccountDto>(AccountErrors.NoUnit);
        var home = await repo.GetResidencyAsync(userId, ct);
        if (home is null) return Result.Failure<AccountDto>(AccountErrors.NoUnit);

        var account = await sender.Send(new GetMyAccountQuery(), ct);
        if (account.IsFailure) return account;
        var open = account.Value!.Fees.Where(f => f.Pending > 0).OrderBy(f => f.Period).ToList();
        if (open.Count == 0) return Result.Failure<AccountDto>(ReceiptUploadErrors.NothingPending);

        List<Guid> feeIds;
        if (request.FeeId is { } feeId)
        {
            if (open.All(f => f.Id != feeId)) return Result.Failure<AccountDto>(ReceiptUploadErrors.FeeNotFound);
            feeIds = [feeId];
        }
        else
        {
            // «Varias cuotas»: las más antiguas que alcanza a cubrir el monto (al menos una).
            var rest = request.Amount;
            feeIds = open.TakeWhile(f => { var takes = rest > 0; rest -= f.Pending; return takes; }).Select(f => f.Id).ToList();
        }

        var key = await storage.SaveAsync(request.File, $"comprobantes/{home.ComplexId}", request.Extension, ct);
        var reporter = await identity.FindByIdAsync(userId, ct);
        finance.AddPayment(new Payment
        {
            ComplexId = home.ComplexId,
            UnitId = home.UnitId,
            Amount = FeeCalculator.Pesos(request.Amount),
            PaidOn = request.PaidOn!.Value,
            Origin = PaymentOrigin.ResidentReceipt,
            Status = PaymentStatus.InValidation,
            FeeIds = feeIds,
            ReportedByUserId = userId,
            ReportedByName = reporter?.FullName ?? "",
            ReceiptKey = key,
            ReceiptFileName = Path.GetFileName(request.FileName),
            ReceiptContentType = request.ContentType,
            CreatedAt = clock.GetUtcNow(),
        });
        await finance.SaveChangesAsync(ct);
        return await sender.Send(new GetMyAccountQuery(), ct);
    }
}
