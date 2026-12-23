using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Rules;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;

namespace Rexi.Application.Finance;

/// <summary>Unidad para el selector de A5 Estado de cuenta, con el nombre del propietario si tiene uno vinculado.</summary>
public sealed record UnitOptionDto(Guid UnitId, string TowerName, string Number, string? OwnerName);

/// <summary>Fila de «Pagos» en el estado de cuenta (todas, también rechazadas y anuladas).</summary>
/// <c>VoidReturnsArrears</c>: anular este pago aplicado deja la unidad en mora (CU-1.02.10-02).
/// <c>Fine</c> y <c>FineItems</c>: multas de las cuotas que cubre un pago con recibo, para la línea «Multas» del recibo.
public sealed record PaymentRowDto(
    Guid Id, DateOnly PaidOn, PaymentStatus Status, PaymentOrigin Origin, PaymentMethod? Method, string? Reference, decimal Amount,
    string? RejectionReason, IReadOnlyList<string> Periods, string? VoidReason = null, bool VoidReturnsArrears = false, string? ReceiptCode = null,
    decimal Fine = 0, IReadOnlyList<Rexi.Application.Fines.FineItemDto>? FineItems = null);

/// <summary>
/// A5 Estado de cuenta de una unidad (CU-1.02.09). <c>Account.Arrears</c> trae los bloqueos por mora que aplican hoy y los
/// suspendidos por un comprobante en validación (CU-1.09.06), con el mismo cálculo que Mi cuenta del residente.
/// </summary>
public sealed record UnitAccountDto(AccountDto Account, string? OwnerName, IReadOnlyList<PaymentRowDto> Payments);

/// <summary>Resultado de registrar un pago: <c>Exact</c> deja la unidad al día; <c>Over</c> deja saldo a favor.</summary>
public enum PaymentOutcome
{
    Exact,
    Over,
}

public sealed record RegisterPaymentResultDto(PaymentOutcome Outcome, decimal Amount, decimal CreditBalance, UnitAccountDto Account);

public static class UnitAccountErrors
{
    public static readonly Error UnitNotFound = new(ErrorKind.NotFound, "Esa unidad no es de este conjunto.");
    /// <summary>
    /// CU-1.02.09-03 y -04 están bloqueados: el orden de aplicación de un abono lo confirma el contador o el abogado.
    /// </summary>
    public static readonly Error PartialBlocked = new(ErrorKind.Conflict,
        "Por ahora solo puedes registrar pagos por el saldo completo o más.", "El abono parcial espera la regla de aplicación del contador.");
}

/// <summary>Las unidades activas del conjunto, por torre y número.</summary>
public sealed record ListAccountUnitsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<UnitOptionDto>>>;

public sealed class ListAccountUnitsHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<ListAccountUnitsQuery, Result<IReadOnlyList<UnitOptionDto>>>
{
    public async Task<Result<IReadOnlyList<UnitOptionDto>>> Handle(ListAccountUnitsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<UnitOptionDto>>(loaded.Error!);
        var towers = (await repo.GetTowerEntitiesAsync(request.ComplexId, ct)).ToDictionary(t => t.Id, t => t.Name);
        var owners = await repo.GetOwnerNamesAsync(request.ComplexId, ct);
        return Result.Success<IReadOnlyList<UnitOptionDto>>((await repo.GetUnitEntitiesAsync(request.ComplexId, ct))
            .Where(u => u.IsActive)
            .Select(u => new UnitOptionDto(u.Id, towers.GetValueOrDefault(u.TowerId, ""), u.Number, owners.GetValueOrDefault(u.Id)))
            .OrderBy(u => u.TowerName).ThenBy(u => u.Number.PadLeft(8, '0'))
            .ToList());
    }
}

public sealed record GetUnitAccountQuery(Guid ComplexId, Guid UnitId) : IRequest<Result<UnitAccountDto>>;

public sealed class GetUnitAccountHandler(
    IResidentialRepository repo, IFinanceRepository finance, Rexi.Application.Fines.IFineRepository fines, Rexi.Application.Bookings.IBookingRepository bookings, IRuleRepository rules, ILateInterestLimits limits, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetUnitAccountQuery, Result<UnitAccountDto>>
{
    public async Task<Result<UnitAccountDto>> Handle(GetUnitAccountQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<UnitAccountDto>(loaded.Error!);
        var unit = await repo.GetUnitAsync(request.UnitId, ct);
        if (unit is null || unit.ComplexId != request.ComplexId) return Result.Failure<UnitAccountDto>(UnitAccountErrors.UnitNotFound);
        var tower = (await repo.GetTowerEntitiesAsync(request.ComplexId, ct)).FirstOrDefault(t => t.Id == unit.TowerId)?.Name ?? "";
        var owners = await repo.GetOwnerNamesAsync(request.ComplexId, ct);

        var sent = await finance.GetSentFeesForUnitAsync(unit.Id, ct);
        var all = await finance.GetAllPaymentsForUnitAsync(unit.Id, ct);
        var today = ColombiaDate.Of(clock.GetUtcNow());
        var account = await ExtraordinaryItems.AttachAsync(finance, AccountBuilder.Build(unit.Id, tower, unit.Number, ResidentRelation.Owner, sent, all, today), ct);
        account = await Rexi.Application.Fines.FineBilling.AttachAsync(fines, account, ct);
        account = await Rexi.Application.Bookings.ZoneFeeBilling.AttachAsync(bookings, account, ct);
        account = await LateInterestBilling.AttachAsync(finance, request.ComplexId, account, sent, all, today, limits.MaxMonthlyPercent, ct);
        // Sin el pago, ¿la unidad quedaría con cuotas vencidas que hoy no tiene?
        bool ReturnsArrears(Payment p) => p.Status == PaymentStatus.Applied && account.OverdueCount == 0
            && AccountBuilder.Build(unit.Id, tower, unit.Number, ResidentRelation.Owner, sent, all.Where(x => x.Id != p.Id).ToList(), today).OverdueCount > 0;
        var periods = sent.ToDictionary(f => f.Id, f => f.Period);
        var withFines = account.Fees.Where(f => f.Fine > 0).ToDictionary(f => f.Id);
        // Sin repartir un abono entre conceptos: el recibo informa las multas de las cuotas a las que se aplicó.
        List<AccountFeeDto> FinedFees(Payment p) => p.ReceiptCode is null ? [] : p.FeeIds.Where(withFines.ContainsKey).Select(id => withFines[id]).ToList();
        PaymentRowDto WithFines(PaymentRowDto row, List<AccountFeeDto> fined) => fined.Count == 0 ? row
            : row with { Fine = fined.Sum(f => f.Fine), FineItems = fined.SelectMany(f => f.FineItems ?? []).ToList() };
        var rows = all.OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.CreatedAt)
            .Select(p => WithFines(new PaymentRowDto(p.Id, p.PaidOn, p.Status, p.Origin, p.Method, p.Reference, p.Amount, p.RejectionReason,
                p.FeeIds.Where(periods.ContainsKey).Select(id => periods[id]).Order().ToList(), p.VoidReason, ReturnsArrears(p), p.ReceiptCode), FinedFees(p)))
            .ToList();
        var arrears = await ArrearsBlocks.ForResidentAsync(rules, request.ComplexId, unit.Id, account, today, ct);
        return Result.Success(new UnitAccountDto(account with { Arrears = arrears }, owners.GetValueOrDefault(unit.Id), rows));
    }
}

/// <summary>
/// CU-1.02.09: la administradora registra un pago recibido directamente (consignación, transferencia o efectivo). Queda aplicado
/// sin depender del residente (-08). El recibo al residente es *Dato pendiente* (se registra en el log).
/// </summary>
public sealed record RegisterPaymentCommand(Guid ComplexId, Guid UnitId, decimal Amount, DateOnly? PaidOn, PaymentMethod? Method, string? Reference)
    : IRequest<Result<RegisterPaymentResultDto>>;

public sealed class RegisterPaymentValidator : AbstractValidator<RegisterPaymentCommand>
{
    public RegisterPaymentValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Escribe el monto");
        RuleFor(x => x.PaidOn).NotNull().WithMessage("Elige la fecha");
        RuleFor(x => x.Method).NotNull().WithMessage("Elige el medio");
        RuleFor(x => x.Reference).MaximumLength(60).WithMessage("La referencia puede tener hasta 60 caracteres");
    }
}

/// <summary>
/// Deja un pago aplicado con su recibo. Lo usan el registro directo de la administradora y la pasarela, para que las reglas sean las mismas.
/// No guarda: quien llama guarda todo junto.
/// </summary>
public static class PaymentApplication
{
    public static async Task ApplyAsync(IFinanceRepository finance, Payment payment, AccountDto account, DateTimeOffset now, CancellationToken ct)
    {
        payment.Status = PaymentStatus.Applied;
        payment.FeeIds = account.Fees.Where(f => f.Pending > 0).OrderBy(f => f.Period).Select(f => f.Id).ToList();
        payment.ReceiptNumber = await finance.NextReceiptNumberAsync(payment.ComplexId, ct);
        payment.CreatedAt = now;
        payment.ResolvedAt = now;
        finance.AddPayment(payment);
    }
}

public sealed class RegisterPaymentHandler(
    IFinanceRepository finance, IIdentityService identity, ICurrentUser user, TimeProvider clock, ISender sender, ILogger<RegisterPaymentHandler> log)
    : IRequestHandler<RegisterPaymentCommand, Result<RegisterPaymentResultDto>>
{
    public async Task<Result<RegisterPaymentResultDto>> Handle(RegisterPaymentCommand request, CancellationToken ct)
    {
        var before = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        if (before.IsFailure) return Result.Failure<RegisterPaymentResultDto>(before.Error!);
        var account = before.Value!.Account;
        var amount = FeeCalculator.Pesos(request.Amount);
        if (amount < account.BalanceDue) return Result.Failure<RegisterPaymentResultDto>(UnitAccountErrors.PartialBlocked);

        var me = user.UserId is { } id ? await identity.FindByIdAsync(id, ct) : null;
        var now = clock.GetUtcNow();
        await PaymentApplication.ApplyAsync(finance, new Payment
        {
            ComplexId = request.ComplexId,
            UnitId = request.UnitId,
            Amount = amount,
            PaidOn = request.PaidOn!.Value,
            Origin = PaymentOrigin.Direct,
            Method = request.Method,
            Reference = string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim(),
            ReportedByUserId = me?.Id ?? Guid.Empty,
            ReportedByName = me?.FullName ?? "",
        }, account, now, ct);
        await finance.SaveChangesAsync(ct);
        // *Dato pendiente:* recibo en PDF al residente (app y correo, aunque no haya activado su cuenta).
        log.LogInformation("Pago directo de {Amount} en la unidad {Unit}: recibo al residente pendiente", amount, request.UnitId);

        var after = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        var credit = after.Value!.Account.CreditBalance;
        return Result.Success(new RegisterPaymentResultDto(credit > 0 ? PaymentOutcome.Over : PaymentOutcome.Exact, amount, credit, after.Value));
    }
}

/// <summary>Resultado de anular: <c>ReturnedToArrears</c> si la unidad volvió a quedar en mora.</summary>
public sealed record VoidPaymentResultDto(bool ReturnedToArrears, UnitAccountDto Account);

public static class VoidPaymentErrors
{
    public static readonly Error NotApplied = new(ErrorKind.NotFound, "Ese pago no está aplicado.");
}

/// <summary>
/// CU-1.02.10: anula un pago aplicado con motivo. No se borra: queda «Anulado» en el historial y el saldo se recalcula.
/// El aviso al residente es *Dato pendiente* (se registra en el log); Mi cuenta muestra la anulación.
/// </summary>
public sealed record VoidPaymentCommand(Guid ComplexId, Guid UnitId, Guid PaymentId, string? Reason) : IRequest<Result<VoidPaymentResultDto>>;

public sealed class VoidPaymentValidator : AbstractValidator<VoidPaymentCommand>
{
    public VoidPaymentValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Escribe el motivo de la anulación")
            .MaximumLength(200).WithMessage("El motivo puede tener hasta 200 caracteres");
    }
}

public sealed class VoidPaymentHandler(IFinanceRepository finance, TimeProvider clock, ISender sender, ILogger<VoidPaymentHandler> log)
    : IRequestHandler<VoidPaymentCommand, Result<VoidPaymentResultDto>>
{
    public async Task<Result<VoidPaymentResultDto>> Handle(VoidPaymentCommand request, CancellationToken ct)
    {
        var before = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        if (before.IsFailure) return Result.Failure<VoidPaymentResultDto>(before.Error!);
        var p = await finance.GetPaymentAsync(request.ComplexId, request.PaymentId, ct);
        if (p is null || p.UnitId != request.UnitId || p.Status != PaymentStatus.Applied)
            return Result.Failure<VoidPaymentResultDto>(VoidPaymentErrors.NotApplied);

        var now = clock.GetUtcNow();
        p.Status = PaymentStatus.Voided;
        p.VoidReason = request.Reason!.Trim();
        p.VoidedAt = now;
        p.UpdatedAt = now;
        await finance.SaveChangesAsync(ct);
        log.LogInformation("Pago {Payment} anulado: aviso al residente pendiente", p.Id);

        var after = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        var returned = before.Value!.Account.OverdueCount == 0 && after.Value!.Account.OverdueCount > 0;
        return Result.Success(new VoidPaymentResultDto(returned, after.Value!));
    }
}
