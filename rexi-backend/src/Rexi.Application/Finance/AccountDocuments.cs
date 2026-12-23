using System.Globalization;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;

namespace Rexi.Application.Finance;

/// <summary>Archivo generado para descargar.</summary>
public sealed record GeneratedFile(byte[] Content, string FileName, string ContentType = "application/pdf");

public static class AccountDocumentErrors
{
    public static readonly Error NoReceipt = new(ErrorKind.NotFound, "Ese pago no tiene recibo.");
    public static readonly Error NotClear = new(ErrorKind.Conflict, "La unidad tiene saldo pendiente.");
    /// <summary>F6: el paz y salvo es del propietario (texto del prototipo).</summary>
    public static readonly Error OwnerOnly = new(ErrorKind.Forbidden, "El paz y salvo lo pide el propietario.");
}

/// <summary>Formatos de los documentos, iguales a los de la interfaz (fechas con mayúscula, pesos sin decimales).</summary>
internal static class DocumentFormat
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");
    private static readonly string[] Months = ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];

    public static string Money(decimal value) => "$ " + value.ToString("#,0", Co);
    public static string Date(DateOnly d) => $"{d.Day} de {Months[d.Month - 1][..3]} de {d.Year}";
    public static string Period(string period) =>
        FeePeriod.TryParse(period, out var p) ? $"{Months[p.Month - 1]} de {p.Year}" : period;
    public static string Method(PaymentMethod? m) => m switch
    {
        PaymentMethod.Consignment => "Consignación",
        PaymentMethod.Transfer => "Transferencia",
        PaymentMethod.Cash => "Efectivo",
        _ => "",
    };
    public static string Unit(string tower, string number) => $"{(tower.Length > 0 ? tower[^1..] + "-" : "")}{number}";
}

/// <summary>CU-1.02.11-01: PDF del recibo de un pago aplicado, con los mismos datos del diálogo «Recibo».</summary>
public sealed record GetPaymentReceiptPdfQuery(Guid ComplexId, Guid UnitId, Guid PaymentId) : IRequest<Result<GeneratedFile>>;

public sealed class GetPaymentReceiptPdfHandler(IResidentialRepository repo, IFinanceRepository finance, IPdfService pdf, ISender sender)
    : IRequestHandler<GetPaymentReceiptPdfQuery, Result<GeneratedFile>>
{
    public async Task<Result<GeneratedFile>> Handle(GetPaymentReceiptPdfQuery request, CancellationToken ct)
    {
        var account = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        if (account.IsFailure) return Result.Failure<GeneratedFile>(account.Error!);
        var p = await finance.GetPaymentAsync(request.ComplexId, request.PaymentId, ct);
        if (p is null || p.UnitId != request.UnitId || p.Status != PaymentStatus.Applied || p.ReceiptCode is null)
            return Result.Failure<GeneratedFile>(AccountDocumentErrors.NoReceipt);
        var complex = await repo.GetComplexAsync(request.ComplexId, ct);
        var a = account.Value!;
        var row = a.Payments.First(r => r.Id == p.Id);
        var bytes = pdf.Render(new PdfDocumentSpec($"Recibo {p.ReceiptCode}", complex?.Name ?? "",
        [
            ("Unidad", DocumentFormat.Unit(a.Account.TowerName, a.Account.Number)),
            ("Propietario", a.OwnerName ?? "Sin nombre"),
            ("Fecha de pago", DocumentFormat.Date(p.PaidOn)),
            ("Medio", p.Origin == PaymentOrigin.Gateway ? "Pago en línea" : DocumentFormat.Method(p.Method)),
            ("Referencia", p.Reference ?? "Sin referencia"),
            ("Aplicado a", row.Periods.Count > 0 ? string.Join(", ", row.Periods.Select(DocumentFormat.Period)) : "Saldo de la unidad"),
            .. Fines(row),
            ("Monto", DocumentFormat.Money(p.Amount)),
        ]));
        return Result.Success(new GeneratedFile(bytes, $"recibo-{p.ReceiptCode}.pdf"));
    }

    /// <summary>La línea «Multas» con el total y cada falta; un pago sin multas no la lleva.</summary>
    private static IEnumerable<(string Label, string Value)> Fines(PaymentRowDto row)
    {
        if (row.Fine <= 0) yield break;
        var items = (row.FineItems ?? []).Select(i => $"{i.Offense}: {DocumentFormat.Money(i.Amount)}");
        yield return ("Multas", string.Join('\n', items.Prepend(DocumentFormat.Money(row.Fine))));
    }
}

/// <summary>
/// Paz y salvo de una unidad al día (CU-1.02.11-02). *Dato pendiente:* el texto legal del certificado; el documento
/// lleva solo los datos que la interfaz ya muestra y la fecha en que se expide.
/// </summary>
internal static class Clearance
{
    public static GeneratedFile Render(IPdfService pdf, string complexName, AccountDto account, string? ownerName, DateOnly today)
    {
        var unit = DocumentFormat.Unit(account.TowerName, account.Number);
        var bytes = pdf.Render(new PdfDocumentSpec("Paz y salvo", complexName,
        [
            ("Unidad", unit),
            ("Propietario", ownerName ?? "Sin nombre"),
            ("Saldo pendiente", DocumentFormat.Money(0)),
            ("Fecha", DocumentFormat.Date(today)),
        ]));
        return new GeneratedFile(bytes, $"paz-y-salvo-{unit}.pdf");
    }
}

/// <summary>La administradora descarga el paz y salvo de una unidad con saldo 0.</summary>
public sealed record GetUnitClearancePdfQuery(Guid ComplexId, Guid UnitId) : IRequest<Result<GeneratedFile>>;

public sealed class GetUnitClearancePdfHandler(IResidentialRepository repo, IPdfService pdf, TimeProvider clock, ISender sender)
    : IRequestHandler<GetUnitClearancePdfQuery, Result<GeneratedFile>>
{
    public async Task<Result<GeneratedFile>> Handle(GetUnitClearancePdfQuery request, CancellationToken ct)
    {
        var account = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        if (account.IsFailure) return Result.Failure<GeneratedFile>(account.Error!);
        var a = account.Value!;
        if (a.Account.BalanceDue > 0) return Result.Failure<GeneratedFile>(AccountDocumentErrors.NotClear);
        var complex = await repo.GetComplexAsync(request.ComplexId, ct);
        return Result.Success(Clearance.Render(pdf, complex?.Name ?? "", a.Account, a.OwnerName, ColombiaDate.Of(clock.GetUtcNow())));
    }
}

/// <summary>El propietario descarga su paz y salvo desde Mi cuenta; el arrendatario no (F6).</summary>
public sealed record GetMyClearancePdfQuery : IRequest<Result<GeneratedFile>>;

public sealed class GetMyClearancePdfHandler(IResidentialRepository repo, IIdentityService identity, ICurrentUser user, IPdfService pdf, TimeProvider clock, ISender sender)
    : IRequestHandler<GetMyClearancePdfQuery, Result<GeneratedFile>>
{
    public async Task<Result<GeneratedFile>> Handle(GetMyClearancePdfQuery request, CancellationToken ct)
    {
        var account = await sender.Send(new GetMyAccountQuery(), ct);
        if (account.IsFailure) return Result.Failure<GeneratedFile>(account.Error!);
        var a = account.Value!;
        if (a.Relation != ResidentRelation.Owner) return Result.Failure<GeneratedFile>(AccountDocumentErrors.OwnerOnly);
        if (a.BalanceDue > 0) return Result.Failure<GeneratedFile>(AccountDocumentErrors.NotClear);
        var home = await repo.GetResidencyAsync(user.UserId!.Value, ct);
        var complex = home is null ? null : await repo.GetComplexAsync(home.ComplexId, ct);
        var me = await identity.FindByIdAsync(user.UserId!.Value, ct);
        return Result.Success(Clearance.Render(pdf, complex?.Name ?? "", a, me?.FullName, ColombiaDate.Of(clock.GetUtcNow())));
    }
}

/// <summary>«Reenviar al residente». *Dato pendiente:* el envío real (correo o notificación); hoy se registra en el log.</summary>
public sealed record ResendReceiptCommand(Guid ComplexId, Guid UnitId, Guid PaymentId) : IRequest<Result<bool>>;

public sealed class ResendReceiptHandler(IFinanceRepository finance, ISender sender, ILogger<ResendReceiptHandler> log)
    : IRequestHandler<ResendReceiptCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ResendReceiptCommand request, CancellationToken ct)
    {
        var account = await sender.Send(new GetUnitAccountQuery(request.ComplexId, request.UnitId), ct);
        if (account.IsFailure) return Result.Failure<bool>(account.Error!);
        var p = await finance.GetPaymentAsync(request.ComplexId, request.PaymentId, ct);
        if (p is null || p.UnitId != request.UnitId || p.Status != PaymentStatus.Applied || p.ReceiptCode is null)
            return Result.Failure<bool>(AccountDocumentErrors.NoReceipt);
        log.LogInformation("Recibo {Receipt} reenviado al residente: envío pendiente", p.ReceiptCode);
        return Result.Success(true);
    }
}
