using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;

namespace Rexi.Application.Finance;

/// <summary>Fila de A5 Comprobantes por validar (CU-1.02.08-01). <c>DaysWaiting</c> cuenta días de Colombia desde que se subió.</summary>
public sealed record ValidatingReceiptDto(
    Guid Id, Guid UnitId, string TowerName, string Number, string ReportedByName, IReadOnlyList<string> Periods,
    DateOnly PaidOn, decimal Amount, PaymentMethod? Method, string? Reference, int DaysWaiting, bool OnHoldForBank,
    bool DuplicateReference, bool HasFile);

/// <summary>Archivo del comprobante para verlo en el diálogo Revisar.</summary>
public sealed record ReceiptFile(Stream Content, string ContentType, string FileName);

public static class ReceiptReviewErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Ese comprobante ya no está por validar.");
    public static readonly Error FileMissing = new(ErrorKind.NotFound, "No encontramos el archivo del comprobante.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer.");
}

internal static class ColombiaDate
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(-5);
    public static DateOnly Of(DateTimeOffset moment) => DateOnly.FromDateTime(moment.ToOffset(Offset).DateTime);
}

/// <summary>CU-1.02.08-01: comprobantes en validación del conjunto, del más antiguo al más reciente.</summary>
public sealed record ListValidatingReceiptsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<ValidatingReceiptDto>>>;

public sealed class ListValidatingReceiptsHandler(IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListValidatingReceiptsQuery, Result<IReadOnlyList<ValidatingReceiptDto>>>
{
    public async Task<Result<IReadOnlyList<ValidatingReceiptDto>>> Handle(ListValidatingReceiptsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<ValidatingReceiptDto>>(loaded.Error!);

        var payments = await finance.GetPaymentsInValidationAsync(request.ComplexId, ct);
        var towers = (await repo.GetTowerEntitiesAsync(request.ComplexId, ct)).ToDictionary(t => t.Id, t => t.Name);
        var units = (await repo.GetUnitEntitiesAsync(request.ComplexId, ct)).ToDictionary(u => u.Id);
        var fees = (await finance.GetFeesByIdsAsync(payments.SelectMany(p => p.FeeIds), ct)).ToDictionary(f => f.Id, f => f.Period);
        var applied = await finance.GetAppliedReferencesAsync(request.ComplexId, ct);
        var today = ColombiaDate.Of(clock.GetUtcNow());

        return Result.Success<IReadOnlyList<ValidatingReceiptDto>>(payments.Select(p =>
        {
            var unit = units.GetValueOrDefault(p.UnitId);
            return new ValidatingReceiptDto(
                p.Id, p.UnitId, unit is null ? "" : towers.GetValueOrDefault(unit.TowerId, ""), unit?.Number ?? "", p.ReportedByName,
                p.FeeIds.Where(fees.ContainsKey).Select(id => fees[id]).Order().ToList(),
                p.PaidOn, p.Amount, p.Method, p.Reference,
                Math.Max(0, today.DayNumber - ColombiaDate.Of(p.CreatedAt).DayNumber), p.OnHoldForBank,
                p.Reference is { Length: > 0 } r && applied.Contains(r), p.ReceiptKey is not null);
        }).ToList());
    }
}

/// <summary>El archivo que subió el residente.</summary>
public sealed record GetReceiptFileQuery(Guid ComplexId, Guid PaymentId) : IRequest<Result<ReceiptFile>>;

public sealed class GetReceiptFileHandler(IResidentialRepository repo, IFinanceRepository finance, IStorageService storage, ICurrentUser user)
    : IRequestHandler<GetReceiptFileQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetReceiptFileQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ReceiptFile>(loaded.Error!);
        var p = await finance.GetPaymentAsync(request.ComplexId, request.PaymentId, ct);
        if (p?.ReceiptKey is null) return Result.Failure<ReceiptFile>(ReceiptReviewErrors.FileMissing);
        var stream = await storage.OpenAsync(p.ReceiptKey, ct);
        return stream is null
            ? Result.Failure<ReceiptFile>(ReceiptReviewErrors.FileMissing)
            : Result.Success(new ReceiptFile(stream, p.ReceiptContentType ?? "application/octet-stream", p.ReceiptFileName ?? "comprobante"));
    }
}

/// <summary>Qué hace la administradora con un comprobante (CU-1.02.08-02 a -05).</summary>
public enum ReceiptDecision
{
    Validate,
    Reject,
    HoldForBank,
    Undo,
}

/// <summary>
/// Validar (queda aplicado), rechazar con motivo, dejar en espera de verificar en el banco o deshacer.
/// Deshacer devuelve el comprobante a «por validar» si se resolvió hace menos de un minuto (*Supuesto*: el aviso dura 8 s).
/// El recibo y el aviso al residente son *Dato pendiente* (se registran en el log).
/// </summary>
public sealed record ReviewReceiptCommand(Guid ComplexId, Guid PaymentId, ReceiptDecision Decision, string? Reason = null)
    : IRequest<Result<ValidatingReceiptDto?>>;

public sealed class ReviewReceiptValidator : AbstractValidator<ReviewReceiptCommand>
{
    public ReviewReceiptValidator()
    {
        When(x => x.Decision == ReceiptDecision.Reject, () =>
        {
            RuleFor(x => x.Reason).NotEmpty().WithMessage("Escribe el motivo; el residente lo verá")
                .MaximumLength(200).WithMessage("El motivo puede tener hasta 200 caracteres");
        });
    }
}

public sealed class ReviewReceiptHandler(
    IResidentialRepository repo, IFinanceRepository finance, ICurrentUser user, TimeProvider clock, ISender sender, ILogger<ReviewReceiptHandler> log)
    : IRequestHandler<ReviewReceiptCommand, Result<ValidatingReceiptDto?>>
{
    private static readonly TimeSpan UndoWindow = TimeSpan.FromMinutes(1);

    public async Task<Result<ValidatingReceiptDto?>> Handle(ReviewReceiptCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ValidatingReceiptDto?>(loaded.Error!);
        var p = await finance.GetPaymentAsync(request.ComplexId, request.PaymentId, ct);
        if (p is null) return Result.Failure<ValidatingReceiptDto?>(ReceiptReviewErrors.NotFound);
        var now = clock.GetUtcNow();

        switch (request.Decision)
        {
            case ReceiptDecision.Undo:
                if (p.Status == PaymentStatus.InValidation) p.OnHoldForBank = false;
                else if (p.Status is PaymentStatus.Applied or PaymentStatus.Rejected && p.ResolvedAt is { } at && now - at <= UndoWindow)
                {
                    p.Status = PaymentStatus.InValidation;
                    p.RejectionReason = null;
                    p.ResolvedAt = null;
                }
                else return Result.Failure<ValidatingReceiptDto?>(ReceiptReviewErrors.CannotUndo);
                break;
            default:
                if (p.Status != PaymentStatus.InValidation) return Result.Failure<ValidatingReceiptDto?>(ReceiptReviewErrors.NotFound);
                if (request.Decision == ReceiptDecision.HoldForBank) p.OnHoldForBank = true;
                else
                {
                    p.Status = request.Decision == ReceiptDecision.Validate ? PaymentStatus.Applied : PaymentStatus.Rejected;
                    // Cada pago aplicado tiene recibo; si se deshace y se vuelve a validar, conserva su número.
                    if (p.Status == PaymentStatus.Applied) p.ReceiptNumber ??= await finance.NextReceiptNumberAsync(request.ComplexId, ct);
                    p.RejectionReason = request.Decision == ReceiptDecision.Reject ? request.Reason!.Trim() : null;
                    p.OnHoldForBank = false;
                    p.ResolvedAt = now;
                    // *Dato pendiente:* recibo en PDF y aviso al residente (app y correo).
                    log.LogInformation("Comprobante {Payment} {Decision}: aviso al residente pendiente", p.Id, request.Decision);
                }
                break;
        }
        p.UpdatedAt = now;
        await finance.SaveChangesAsync(ct);

        if (p.Status != PaymentStatus.InValidation) return Result.Success<ValidatingReceiptDto?>(null);
        var list = await sender.Send(new ListValidatingReceiptsQuery(request.ComplexId), ct);
        return Result.Success(list.Value!.FirstOrDefault(r => r.Id == p.Id));
    }
}
