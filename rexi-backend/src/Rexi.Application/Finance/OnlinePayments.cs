using System.Security.Cryptography;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;

namespace Rexi.Application.Finance;

/// <summary>
/// El residente (propietario o arrendatario) inicia un pago en línea por el saldo completo de sus cuotas enviadas.
/// Si ya tenía uno sin respuesta por el mismo valor, vuelve a ese: así un segundo toque no lo hace pagar dos veces.
/// </summary>
/// <param name="ReturnUrl">Página de retorno; se le agrega la referencia.</param>
public sealed record StartOnlinePaymentCommand(string ReturnUrl) : IRequest<Result<OnlinePaymentDto>>;

public sealed class StartOnlinePaymentHandler(
    IResidentialRepository repo, IPaymentIntentRepository intents, IIdentityService identity, ICurrentUser user, TimeProvider clock, ISender sender,
    ILogger<StartOnlinePaymentHandler> log, IPaymentGateway? gateway = null)
    : IRequestHandler<StartOnlinePaymentCommand, Result<OnlinePaymentDto>>
{
    public async Task<Result<OnlinePaymentDto>> Handle(StartOnlinePaymentCommand request, CancellationToken ct)
    {
        if (gateway is null) return Result.Failure<OnlinePaymentDto>(OnlinePaymentErrors.Off);
        var account = await sender.Send(new GetMyAccountQuery(), ct);
        if (account.IsFailure) return Result.Failure<OnlinePaymentDto>(account.Error!);
        var amount = account.Value!.BalanceDue;
        if (amount <= 0) return Result.Failure<OnlinePaymentDto>(OnlinePaymentErrors.NoBalance);

        var userId = user.UserId!.Value;
        var home = (await repo.GetResidencyAsync(userId, ct))!;
        var open = await intents.FindPendingAsync(home.UnitId, userId, ct);
        if (open?.CheckoutUrl is not null && open.Amount == amount && open.Provider == gateway.Provider)
            return Result.Success(OnlinePayments.ToDto(open, null));

        var me = await identity.FindByIdAsync(userId, ct);
        var intent = new PaymentIntent(home.ComplexId, home.UnitId, userId, me?.FullName ?? "", amount, gateway.Provider, OnlinePayments.NewReference(), clock.GetUtcNow());
        // Se guarda antes de llamar al proveedor: si confirma muy rápido, la referencia ya existe.
        intents.Add(intent);
        if (!await intents.TrySaveAsync(ct)) return Result.Failure<OnlinePaymentDto>(OnlinePaymentErrors.ProviderDown);
        try
        {
            var separator = request.ReturnUrl.Contains('?') ? '&' : '?';
            intent.SetCheckout(await gateway.CreateCheckoutAsync(new GatewayCheckout(intent.Reference, amount, $"{request.ReturnUrl}{separator}ref={intent.Reference}"), ct));
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(e, "La pasarela {Provider} no abrió el pago {Reference}", gateway.Provider, intent.Reference);
            intent.Fail(null, clock.GetUtcNow());
            await intents.TrySaveAsync(ct);
            return Result.Failure<OnlinePaymentDto>(OnlinePaymentErrors.ProviderDown);
        }
        return await intents.TrySaveAsync(ct)
            ? Result.Success(OnlinePayments.ToDto(intent, null))
            : Result.Failure<OnlinePaymentDto>(OnlinePaymentErrors.ProviderDown);
    }
}

internal static class OnlinePayments
{
    /// <summary>Aleatoria: no se adivina y no dice de qué unidad es.</summary>
    public static string NewReference() => $"RX-{Convert.ToHexString(RandomNumberGenerator.GetBytes(10))}";

    public static OnlinePaymentDto ToDto(PaymentIntent i, Payment? payment) => new(i.Reference, payment?.Amount ?? i.Amount, i.Status, i.CheckoutUrl, payment?.ReceiptCode);
}

/// <summary>Cómo va un pago en línea de quien pregunta (pantalla de retorno).</summary>
public sealed record GetOnlinePaymentQuery(string Reference) : IRequest<Result<OnlinePaymentDto>>;

public sealed class GetOnlinePaymentHandler(IPaymentIntentRepository intents, IFinanceRepository finance, ICurrentUser user)
    : IRequestHandler<GetOnlinePaymentQuery, Result<OnlinePaymentDto>>
{
    public async Task<Result<OnlinePaymentDto>> Handle(GetOnlinePaymentQuery request, CancellationToken ct)
    {
        var intent = await intents.FindAsync(request.Reference, ct);
        if (intent is null || intent.UserId != user.UserId) return Result.Failure<OnlinePaymentDto>(OnlinePaymentErrors.NotFound);
        var payment = intent.PaymentId is { } id ? await finance.GetPaymentAsync(intent.ComplexId, id, ct) : null;
        return Result.Success(OnlinePayments.ToDto(intent, payment));
    }
}

/// <summary>
/// Notificación del proveedor (webhook). La firma es obligatoria: sin ella no se lee nada. Una referencia que no es nuestra o una notificación
/// repetida también salen bien, para que el proveedor no insista.
/// </summary>
public sealed record ReceiveGatewayNotificationCommand(string Provider, string Body, string? Signature) : IRequest<Result>;

public sealed class ReceiveGatewayNotificationHandler(ISender sender, ILogger<ReceiveGatewayNotificationHandler> log, IPaymentGateway? gateway = null)
    : IRequestHandler<ReceiveGatewayNotificationCommand, Result>
{
    public async Task<Result> Handle(ReceiveGatewayNotificationCommand request, CancellationToken ct)
    {
        if (gateway is null || request.Provider != gateway.Provider) return Result.Failure(OnlinePaymentErrors.UnknownProvider);
        if (gateway.ReadNotification(request.Body, request.Signature) is not { } transaction)
        {
            // Sin el contenido: puede traer datos del pagador.
            log.LogWarning("Se rechazó una notificación de {Provider}: la firma no coincide o no se entiende ({Length} caracteres)", gateway.Provider, request.Body.Length);
            return Result.Failure(OnlinePaymentErrors.BadSignature);
        }
        await sender.Send(new SettleOnlinePaymentCommand(transaction), ct);
        return Result.Success();
    }
}

/// <summary>
/// Cierra una intención con lo que dijo el proveedor. Aprobada: aplica el pago por el valor confirmado, igual que un pago directo (lo que sobre
/// es saldo a favor), y le da recibo. Rechazada: queda fallida y el saldo no cambia. La misma referencia nunca se aplica dos veces.
/// Solo se envía con una transacción ya verificada (firma o consulta directa al proveedor).
/// </summary>
public sealed record SettleOnlinePaymentCommand(GatewayTransaction Transaction) : IRequest;

public sealed class SettleOnlinePaymentHandler(
    IPaymentIntentRepository intents, IFinanceRepository finance, TimeProvider clock, IPaymentNotifier notifier, ILogger<SettleOnlinePaymentHandler> log)
    : IRequestHandler<SettleOnlinePaymentCommand>
{
    private const int MaxAttempts = 5;

    public async Task Handle(SettleOnlinePaymentCommand request, CancellationToken ct)
    {
        for (var i = 0; i < MaxAttempts; i++)
            if (await TrySettleAsync(request.Transaction, ct)) return;
        // El proveedor recibe un error y vuelve a avisar; si no, lo recoge la conciliación.
        throw new ConflictException("Este pago se está confirmando en otro proceso.");
    }

    /// <summary>False si otro proceso cambió la intención o tomó el consecutivo del recibo: hay que leer de nuevo.</summary>
    private async Task<bool> TrySettleAsync(GatewayTransaction t, CancellationToken ct)
    {
        var intent = await intents.FindAsync(t.Reference, ct);
        if (intent is null)
        {
            log.LogWarning("Llegó una confirmación de una referencia que no es de Rexi");
            return true;
        }
        var now = clock.GetUtcNow();
        Payment? applied = null;
        switch (t.Status)
        {
            case GatewayStatus.Approved when intent.Status != PaymentIntentStatus.Approved:
                var amount = FeeCalculator.Pesos(t.Amount);
                if (amount <= 0)
                {
                    log.LogError("La pasarela aprobó {Reference} sin un valor válido; no se aplica", intent.Reference);
                    return true;
                }
                if (amount != intent.Amount)
                    log.LogWarning("El pago {Reference} se inició por {Expected} y se confirmó por {Amount}", intent.Reference, intent.Amount, amount);
                var today = ColombiaDate.Of(now);
                var account = AccountBuilder.Build(intent.UnitId, "", "", ResidentRelation.Owner,
                    await finance.GetSentFeesForUnitAsync(intent.UnitId, ct), await finance.GetAllPaymentsForUnitAsync(intent.UnitId, ct), today);
                var payment = new Payment
                {
                    ComplexId = intent.ComplexId,
                    UnitId = intent.UnitId,
                    Amount = amount,
                    PaidOn = t.PaidAt is { } at ? ColombiaDate.Of(at) : today,
                    Origin = PaymentOrigin.Gateway,
                    Reference = intent.Reference,
                    ReportedByUserId = intent.UserId,
                    ReportedByName = intent.PayerName,
                };
                await PaymentApplication.ApplyAsync(finance, payment, account, now, ct);
                intent.Approve(payment.Id, t.TransactionId, now);
                applied = payment;
                break;
            case GatewayStatus.Rejected or GatewayStatus.Unknown when intent.Status == PaymentIntentStatus.Pending:
                intent.Fail(t.TransactionId, now);
                break;
            default:
                // Repetida, sigue pendiente, o un rechazo que llega después de aprobar: no cambia nada.
                return true;
        }
        if (!await intents.TrySaveAsync(ct)) return false;
        log.LogInformation("Pago en línea {Reference}: {Status}", intent.Reference, intent.Status);
        if (applied is not null) await notifier.AppliedAsync(applied, ct);
        return true;
    }
}

/// <summary>
/// Le pregunta al proveedor por la intención que más lleva sin respuesta y la concilia. Devuelve true si conviene seguir con la siguiente.
/// Se envía una vez por ámbito: cada intención usa su propio contexto de datos.
/// </summary>
public sealed record ReconcileOnlinePaymentCommand : IRequest<bool>;

public sealed class ReconcileOnlinePaymentHandler(
    IPaymentIntentRepository intents, TimeProvider clock, ISender sender, ILogger<ReconcileOnlinePaymentHandler> log, IPaymentGateway? gateway = null)
    : IRequestHandler<ReconcileOnlinePaymentCommand, bool>
{
    public async Task<bool> Handle(ReconcileOnlinePaymentCommand request, CancellationToken ct)
    {
        if (gateway is null) return false;
        var now = clock.GetUtcNow();
        if (await intents.NextToCheckAsync(now, ct) is not { } intent) return false;
        // Se aparta antes de preguntar: si otra instancia la tomó, este guardado falla. Si sigue pendiente, se consulta en otros 30 minutos.
        intent.ScheduleCheck(now);
        if (!await intents.TrySaveAsync(ct)) return true;
        if (intent.Provider != gateway.Provider)
        {
            log.LogWarning("El pago {Reference} es de {Provider}, que ya no está activo; hay que revisarlo a mano", intent.Reference, intent.Provider);
            return true;
        }
        try
        {
            var transaction = await gateway.GetStatusAsync(intent.Reference, ct);
            if (transaction.Reference == intent.Reference) await sender.Send(new SettleOnlinePaymentCommand(transaction), ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(e, "No se pudo conciliar el pago {Reference}; se intenta de nuevo más tarde", intent.Reference);
        }
        return true;
    }
}
