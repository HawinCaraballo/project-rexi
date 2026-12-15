using MediatR;
using FluentValidation;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;

namespace Rexi.Application.Finance;

/// <summary>Estado del envío de recibos de un mes (CU-1.02.05).</summary>
public enum ReceiptDispatchStatus
{
    /// <summary>No hay envío en curso y quedan cuotas en borrador (o no hay cuotas).</summary>
    Idle,
    Sending,
    Completed,
    /// <summary>Se canceló: lo enviado no se devuelve y lo demás sigue en borrador (*Supuesto* de E02).</summary>
    Cancelled,
}

/// <summary>Avance del envío: «n de total».</summary>
public sealed record ReceiptDispatchDto(string Period, int Total, int Sent, ReceiptDispatchStatus Status);

/// <summary>
/// Cola de envío de recibos. La implementación (Infrastructure) envía una cuota a la vez en segundo plano,
/// la marca enviada y deja el avance consultable. Cancelar detiene lo que falta.
/// </summary>
public interface IReceiptDispatcher
{
    /// <summary>Encola el envío; si ya hay uno en curso para ese mes, devuelve ese (idempotente).</summary>
    ReceiptDispatchDto Start(Guid complexId, string period, IReadOnlyList<Guid> feeIds);
    /// <summary>Envío que la cola conoce (en curso o terminado desde que arrancó la API); null si no hay.</summary>
    ReceiptDispatchDto? Get(Guid complexId, string period);
    /// <summary>Pide detener el envío en curso; devuelve el avance en ese momento o null si no había.</summary>
    ReceiptDispatchDto? Cancel(Guid complexId, string period);
}

/// <summary>Entrega de un recibo: PDF y aviso por la app y por correo.</summary>
public interface IReceiptSender
{
    Task SendAsync(Fee fee, CancellationToken ct);
}

public static class ReceiptErrors
{
    public static readonly Error NothingToSend = new(ErrorKind.NotFound, "No hay cuotas en borrador para enviar en ese mes.");
}

/// <summary>Sin envío en la cola, el avance sale de las cuotas: enviadas contra las que siguen en borrador.</summary>
internal static class ReceiptProgress
{
    public static ReceiptDispatchDto FromFees(string period, IReadOnlyList<Fee> fees)
    {
        var sent = fees.Count(f => f.Status == FeeStatus.Sent);
        var drafts = fees.Count(f => f.Status == FeeStatus.Draft);
        var status = drafts == 0 && sent > 0 ? ReceiptDispatchStatus.Completed : ReceiptDispatchStatus.Idle;
        return new ReceiptDispatchDto(period, sent + drafts, sent, status);
    }
}

/// <summary>CU-1.02.05: envía los recibos del borrador. Idempotente: repetirla no reenvía ni duplica.</summary>
public sealed record SendReceiptsCommand(Guid ComplexId, string Period) : IRequest<Result<ReceiptDispatchDto>>;

public sealed class SendReceiptsValidator : AbstractValidator<SendReceiptsCommand>
{
    public SendReceiptsValidator() => RuleFor(x => x.Period).ValidPeriod();
}

public sealed class SendReceiptsHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, IReceiptDispatcher dispatcher)
    : IRequestHandler<SendReceiptsCommand, Result<ReceiptDispatchDto>>
{
    public async Task<Result<ReceiptDispatchDto>> Handle(SendReceiptsCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ReceiptDispatchDto>(loaded.Error!);
        FeePeriod.TryParse(request.Period, out var period);
        var key = period.ToString();
        if (dispatcher.Get(request.ComplexId, key) is { Status: ReceiptDispatchStatus.Sending } running) return Result.Success(running);

        var fees = await finance.GetFeesAsync(request.ComplexId, key, false, ct);
        var drafts = fees.Where(f => f.Status == FeeStatus.Draft).Select(f => f.Id).ToList();
        if (drafts.Count == 0)
        {
            // Ya se enviaron todas: se responde el resultado, no se reenvía.
            return fees.Any(f => f.Status == FeeStatus.Sent)
                ? Result.Success(ReceiptProgress.FromFees(key, fees))
                : Result.Failure<ReceiptDispatchDto>(ReceiptErrors.NothingToSend);
        }
        return Result.Success(dispatcher.Start(request.ComplexId, key, drafts));
    }
}

/// <summary>Avance del envío de recibos del mes.</summary>
public sealed record GetReceiptDispatchQuery(Guid ComplexId, string Period) : IRequest<Result<ReceiptDispatchDto>>;

public sealed class GetReceiptDispatchValidator : AbstractValidator<GetReceiptDispatchQuery>
{
    public GetReceiptDispatchValidator() => RuleFor(x => x.Period).ValidPeriod();
}

public sealed class GetReceiptDispatchHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, IReceiptDispatcher dispatcher)
    : IRequestHandler<GetReceiptDispatchQuery, Result<ReceiptDispatchDto>>
{
    public async Task<Result<ReceiptDispatchDto>> Handle(GetReceiptDispatchQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ReceiptDispatchDto>(loaded.Error!);
        FeePeriod.TryParse(request.Period, out var period);
        var key = period.ToString();
        return Result.Success(dispatcher.Get(request.ComplexId, key) ?? ReceiptProgress.FromFees(key, await finance.GetFeesAsync(request.ComplexId, key, false, ct)));
    }
}

/// <summary>«Cancelar envío»: detiene lo que falta. Lo enviado no se devuelve.</summary>
public sealed record CancelReceiptDispatchCommand(Guid ComplexId, string Period) : IRequest<Result<ReceiptDispatchDto>>;

public sealed class CancelReceiptDispatchValidator : AbstractValidator<CancelReceiptDispatchCommand>
{
    public CancelReceiptDispatchValidator() => RuleFor(x => x.Period).ValidPeriod();
}

public sealed class CancelReceiptDispatchHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, IReceiptDispatcher dispatcher)
    : IRequestHandler<CancelReceiptDispatchCommand, Result<ReceiptDispatchDto>>
{
    public async Task<Result<ReceiptDispatchDto>> Handle(CancelReceiptDispatchCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ReceiptDispatchDto>(loaded.Error!);
        FeePeriod.TryParse(request.Period, out var period);
        var key = period.ToString();
        return Result.Success(dispatcher.Cancel(request.ComplexId, key) ?? ReceiptProgress.FromFees(key, await finance.GetFeesAsync(request.ComplexId, key, false, ct)));
    }
}
