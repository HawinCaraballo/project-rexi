using System.Globalization;
using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Residential;
using Rexi.Domain.Bookings;
using Rexi.Domain.Finance;
using Rexi.Domain.Gate;
using Rexi.Domain.Parcels;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Residential;

namespace Rexi.Application.Reports;

/// <summary>
/// Datos crudos del conjunto para el informe de asamblea (E08 › CU-1.08.09). Se agregan en el handler y nunca salen
/// por unidad ni con nombres (Ley 1581, F8c Decisión 5).
/// </summary>
public interface IAssemblyReportSource
{
    Task<IReadOnlyList<Fee>> SentFeesAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Payment>> PaymentsAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<PqrsCase>> PqrsAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<BookingZone>> ZonesAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Booking>> BookingsAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<GateEvent>> GateEventsAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Parcel>> ParcelsAsync(Guid complexId, CancellationToken ct);

    /// <summary>Gastos activos con el nombre de su categoría (sin soporte ni proveedor).</summary>
    Task<IReadOnlyList<ExpenseFact>> ExpensesAsync(Guid complexId, CancellationToken ct);

    Task<IReadOnlyList<BudgetFact>> BudgetAsync(Guid complexId, CancellationToken ct);
}

public sealed record ExpenseFact(DateOnly Date, string Category, decimal Amount);

public sealed record BudgetFact(int Year, decimal Amount);

public sealed record AmountDto(string Label, decimal Amount);

/// <summary>Gastos del periodo por categoría. <c>Budgeted</c> y <c>ExecutionPercent</c> solo si el periodo es de un solo año con presupuesto.</summary>
public sealed record ExpensesSummaryDto(decimal Total, IReadOnlyList<AmountDto> ByCategory, decimal? Budgeted, int? ExecutionPercent);

public sealed record CollectionDto(decimal Billed, decimal Collected);

/// <summary>Cartera al corte de hoy: solo conteos y el saldo total, nunca por unidad.</summary>
public sealed record PortfolioDto(int Units, int OneOverdue, int TwoOrMore, decimal ArrearsBalance);

public sealed record CountDto(string Label, int Count);

public sealed record PqrsSummaryDto(int Filed, int? AverageBusinessDays, int Unanswered, int Overdue, IReadOnlyList<CountDto> ByCategory);

public sealed record AccessDto(int Visitors, int VehicleEntries, int Parcels);

/// <summary>
/// A7 Informe de asamblea. Cada sección es <c>null</c> cuando no hay datos en el periodo, para mostrar «Sin datos en este
/// periodo» y no ceros engañosos. <c>DataSince</c> es el primer mes con datos del conjunto (AAAA-MM), o <c>null</c>.
/// </summary>
public sealed record AssemblyReportDto(
    string From, string To, DateOnly CutOff, string? DataSince,
    CollectionDto? Collection, PortfolioDto? Portfolio, PqrsSummaryDto? Pqrs, IReadOnlyList<CountDto>? Zones, AccessDto? Access,
    ExpensesSummaryDto? Expenses = null);

public static class AssemblyReportErrors
{
    public const string RangeMessage = "Debe ser igual o después de «Desde»";
}

/// <summary>Periodo del informe: año completo o rango de meses, como AAAA-MM.</summary>
internal static class ReportPeriod
{
    public static bool IsMonth(string? s) => FeePeriod.TryParse(s, out _);

    public static string Month(DateOnly d) => $"{d.Year:D4}-{d.Month:D2}";

    public static string Month(DateTimeOffset t) => Month(PqrsRules.Day(t));

    public static bool In(string month, string from, string to) =>
        string.CompareOrdinal(month, from) >= 0 && string.CompareOrdinal(month, to) <= 0;

    public static void Rules<T>(AbstractValidator<T> v, Func<T, string?> from, Func<T, string?> to)
    {
        v.RuleFor(x => from(x)).Must(IsMonth).WithMessage("Elige el mes").OverridePropertyName("from");
        v.RuleFor(x => to(x)).Must(IsMonth).WithMessage("Elige el mes").OverridePropertyName("to");
        v.RuleFor(x => to(x)).Must((x, t) => !IsMonth(from(x)) || !IsMonth(t) || string.CompareOrdinal(t, from(x)) >= 0)
            .WithMessage(AssemblyReportErrors.RangeMessage).OverridePropertyName("to");
    }
}

public sealed record GetAssemblyReportQuery(Guid ComplexId, string? From, string? To) : IRequest<Result<AssemblyReportDto>>;

public sealed class GetAssemblyReportValidator : AbstractValidator<GetAssemblyReportQuery>
{
    public GetAssemblyReportValidator() => ReportPeriod.Rules(this, x => x.From, x => x.To);
}

public sealed class GetAssemblyReportHandler(IResidentialRepository repo, IAssemblyReportSource source, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetAssemblyReportQuery, Result<AssemblyReportDto>>
{
    public async Task<Result<AssemblyReportDto>> Handle(GetAssemblyReportQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<AssemblyReportDto>(loaded.Error!);
        return Result.Success(await AssemblyReportBuilder.BuildAsync(repo, source, request.ComplexId, request.From!, request.To!, clock.GetUtcNow(), ct));
    }
}

internal static class AssemblyReportBuilder
{
    private static readonly Dictionary<PqrsCategory, string> Categories = new()
    {
        [PqrsCategory.Noise] = "Ruido",
        [PqrsCategory.Maintenance] = "Mantenimiento",
        [PqrsCategory.Security] = "Seguridad",
        [PqrsCategory.Billing] = "Cobro",
        [PqrsCategory.Other] = "Otro",
    };

    /// <summary>Recaudo: lo facturado en cuotas enviadas del periodo y lo aplicado en pagos con fecha del periodo.</summary>
    public static CollectionDto Collection(IReadOnlyList<Fee> fees, IReadOnlyList<Payment> payments, string from, string to) => new(
        fees.Where(f => ReportPeriod.In(f.Period, from, to)).Sum(f => f.Total),
        payments.Where(p => p.Status == PaymentStatus.Applied && ReportPeriod.In(ReportPeriod.Month(p.PaidOn), from, to)).Sum(p => p.Amount));

    /// <summary>Cartera al corte de hoy (no depende del periodo), con la misma cuenta del estado de cuenta. Sin cuotas, <c>null</c>.</summary>
    public static async Task<PortfolioDto?> PortfolioAsync(
        IResidentialRepository repo, Guid complexId, IReadOnlyList<Fee> fees, IReadOnlyList<Payment> payments, DateOnly today, CancellationToken ct)
    {
        if (fees.Count == 0) return null;
        var units = (await repo.GetUnitEntitiesAsync(complexId, ct)).Where(u => u.IsActive).ToList();
        var feesBy = fees.ToLookup(f => f.UnitId);
        var paysBy = payments.ToLookup(p => p.UnitId);
        var accounts = units
            .Select(u => AccountBuilder.Build(u.Id, "", u.Number, ResidentRelation.Owner, feesBy[u.Id].ToList(), paysBy[u.Id].ToList(), today))
            .ToList();
        return new PortfolioDto(
            units.Count,
            accounts.Count(a => a.OverdueCount == 1),
            accounts.Count(a => a.OverdueCount >= 2),
            accounts.Where(a => a.OverdueCount > 0).Sum(a => a.BalanceDue));
    }

    /// <summary>Gastos del periodo; <c>null</c> si no hay. Con un solo año y presupuesto, suma la ejecución contra el presupuesto anual.</summary>
    public static ExpensesSummaryDto? ExpensesOf(IReadOnlyList<ExpenseFact> facts, IReadOnlyList<BudgetFact> budget, string from, string to)
    {
        var inRange = facts.Where(e => ReportPeriod.In(ReportPeriod.Month(e.Date), from, to)).ToList();
        if (inRange.Count == 0) return null;
        var total = inRange.Sum(e => e.Amount);
        decimal? budgeted = null;
        int? percent = null;
        if (from[..4] == to[..4] && int.Parse(from[..4], CultureInfo.InvariantCulture) is var year && budget.Where(b => b.Year == year).Sum(b => b.Amount) is > 0 and var annual)
        {
            budgeted = annual;
            percent = (int)Math.Round(total / annual * 100, MidpointRounding.AwayFromZero);
        }
        return new ExpensesSummaryDto(
            total, inRange.GroupBy(e => e.Category).OrderBy(g => g.Key).Select(g => new AmountDto(g.Key, g.Sum(e => e.Amount))).ToList(), budgeted, percent);
    }

    public static async Task<AssemblyReportDto> BuildAsync(
        IResidentialRepository repo, IAssemblyReportSource source, Guid complexId, string from, string to, DateTimeOffset now, CancellationToken ct)
    {
        var today = PqrsRules.Day(now);
        var fees = await source.SentFeesAsync(complexId, ct);
        var payments = await source.PaymentsAsync(complexId, ct);
        var pqrs = await source.PqrsAsync(complexId, ct);
        var zones = await source.ZonesAsync(complexId, ct);
        var bookings = await source.BookingsAsync(complexId, ct);
        var gate = (await source.GateEventsAsync(complexId, ct)).Where(e => e.UndoneAt is null && e.VoidedBy is null).ToList();
        var parcels = await source.ParcelsAsync(complexId, ct);
        var expenseFacts = await source.ExpensesAsync(complexId, ct);
        var budgetFacts = await source.BudgetAsync(complexId, ct);
        bool In(string month) => ReportPeriod.In(month, from, to);

        var recaudo = Collection(fees, payments, from, to);
        var collection = recaudo.Billed > 0 ? recaudo : null;
        var portfolio = await PortfolioAsync(repo, complexId, fees, payments, today, ct);

        // PQRS radicadas en el periodo. El tiempo de respuesta cuenta hasta la última respuesta de las ya resueltas.
        var filed = pqrs.Where(p => In(ReportPeriod.Month(p.CreatedAt))).ToList();
        PqrsSummaryDto? pqrsSummary = null;
        if (filed.Count > 0)
        {
            var times = filed.Where(p => !p.Pending)
                .Select(p => p.Events.Where(e => e.Kind == PqrsEventKind.Answer).OrderBy(e => e.At).LastOrDefault() is { } answer
                    ? ColombiaHolidays.BusinessDaysBetween(PqrsRules.Day(p.CreatedAt), PqrsRules.Day(answer.At))
                    : (int?)null)
                .OfType<int>()
                .ToList();
            pqrsSummary = new PqrsSummaryDto(
                filed.Count,
                times.Count > 0 ? (int)Math.Round(times.Average(), MidpointRounding.AwayFromZero) : null,
                filed.Count(p => p.Pending),
                filed.Count(p => p.Pending && PqrsRules.Deadline(p, now).State == PqrsDeadlineState.Overdue),
                Categories.Select(c => new CountDto(c.Value, filed.Count(p => p.Category == c.Key))).Where(c => c.Count > 0).ToList());
        }

        // Zonas comunes: reservas confirmadas por zona en el periodo.
        var zoneCounts = zones.OrderBy(z => z.Name)
            .Select(z => new CountDto(z.Name, bookings.Count(b => b.ZoneId == z.Id && b.Status == BookingStatus.Confirmed && In(ReportPeriod.Month(b.Date)))))
            .ToList();

        // Accesos de la bitácora de portería y encomiendas recibidas en el periodo.
        var inGate = gate.Where(e => In(ReportPeriod.Month(e.At))).ToList();
        var access = new AccessDto(
            inGate.Count(e => e.Kind == GateEventKind.Entry),
            inGate.Count(e => e.VehicleId is not null && e.Kind is GateEventKind.Entry or GateEventKind.Resident),
            parcels.Count(p => In(ReportPeriod.Month(p.ArrivedAt))));

        var months = fees.Select(f => f.Period)
            .Concat(payments.Where(p => p.Status == PaymentStatus.Applied).Select(p => ReportPeriod.Month(p.PaidOn)))
            .Concat(pqrs.Select(p => ReportPeriod.Month(p.CreatedAt)))
            .Concat(bookings.Select(b => ReportPeriod.Month(b.Date)))
            .Concat(gate.Select(e => ReportPeriod.Month(e.At)))
            .Concat(parcels.Select(p => ReportPeriod.Month(p.ArrivedAt)))
            .Concat(expenseFacts.Select(e => ReportPeriod.Month(e.Date)))
            .Order(StringComparer.Ordinal)
            .ToList();

        return new AssemblyReportDto(
            from, to, today, months.FirstOrDefault(),
            collection, portfolio, pqrsSummary,
            zoneCounts.Any(z => z.Count > 0) ? zoneCounts : null,
            access is { Visitors: 0, VehicleEntries: 0, Parcels: 0 } ? null : access,
            ExpensesOf(expenseFacts, budgetFacts, from, to));
    }
}

/// <summary>Secciones del informe, en el orden del PDF, con la clave de su nota.</summary>
public static class AssemblySections
{
    public static readonly IReadOnlyList<(string Key, string Title)> All =
    [
        ("recaudo", "Recaudo"),
        ("cartera", "Cartera y mora"),
        ("pqrs", "PQRS"),
        ("zonas", "Zonas comunes"),
        ("accesos", "Accesos"),
        ("gastos", "Gastos y presupuesto"),
    ];
}

/// <summary>Descargar el PDF del periodo con una nota opcional por sección (CU-1.08.09-05).</summary>
public sealed record GetAssemblyReportPdfCommand(Guid ComplexId, string? From, string? To, IReadOnlyDictionary<string, string>? Notes)
    : IRequest<Result<GeneratedFile>>;

public sealed class GetAssemblyReportPdfValidator : AbstractValidator<GetAssemblyReportPdfCommand>
{
    public const int NoteMax = 600;

    public GetAssemblyReportPdfValidator()
    {
        ReportPeriod.Rules(this, x => x.From, x => x.To);
        RuleForEach(x => x.Notes).Must(n => (n.Value ?? "").Length <= NoteMax)
            .WithMessage($"Escribe hasta {NoteMax} caracteres").OverridePropertyName("notes");
    }
}

public sealed class GetAssemblyReportPdfHandler(IResidentialRepository repo, IAssemblyReportSource source, ICurrentUser user, IPdfService pdf, TimeProvider clock)
    : IRequestHandler<GetAssemblyReportPdfCommand, Result<GeneratedFile>>
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    public async Task<Result<GeneratedFile>> Handle(GetAssemblyReportPdfCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<GeneratedFile>(loaded.Error!);
        var from = request.From!;
        var to = request.To!;
        var r = await AssemblyReportBuilder.BuildAsync(repo, source, request.ComplexId, from, to, clock.GetUtcNow(), ct);
        var notes = request.Notes ?? new Dictionary<string, string>();

        var wholeYear = from.EndsWith("-01", StringComparison.Ordinal) && to.EndsWith("-12", StringComparison.Ordinal) && from[..4] == to[..4];
        var period = wholeYear ? $"Año {from[..4]}" : from == to ? DocumentFormat.Period(from) : $"{DocumentFormat.Period(from)} a {DocumentFormat.Period(to)}";
        var rows = new List<(string, string)>();
        const string none = "Sin datos en este periodo.";
        string Pct(decimal a, decimal b) => b == 0 ? "Sin datos" : $"{Math.Round(a / b * 100, MidpointRounding.AwayFromZero):0} %";
        string Units(int n) => n == 1 ? "1 unidad" : $"{n} unidades";

        foreach (var (key, title) in AssemblySections.All)
        {
            var heading = key == "cartera" ? $"Cartera y mora al {DocumentFormat.Date(r.CutOff)}" : title;
            switch (key)
            {
                case "recaudo" when r.Collection is { } c:
                    rows.Add(($"{heading} | Facturado", DocumentFormat.Money(c.Billed)));
                    rows.Add(($"{heading} | Recaudado", DocumentFormat.Money(c.Collected)));
                    rows.Add(($"{heading} | Recaudo", Pct(c.Collected, c.Billed)));
                    break;
                case "cartera" when r.Portfolio is { Units: > 0 } p:
                    var one = (int)Math.Round(p.OneOverdue * 100m / p.Units, MidpointRounding.AwayFromZero);
                    var two = (int)Math.Round(p.TwoOrMore * 100m / p.Units, MidpointRounding.AwayFromZero);
                    rows.Add(($"{heading} | Unidades al día", $"{100 - one - two} %"));
                    rows.Add(($"{heading} | Saldo en mora", DocumentFormat.Money(p.ArrearsBalance)));
                    rows.Add(($"{heading} | 1 cuota vencida", $"{Units(p.OneOverdue)} ({one} % del conjunto)"));
                    rows.Add(($"{heading} | 2 o más cuotas vencidas", $"{Units(p.TwoOrMore)} ({two} % del conjunto)"));
                    rows.Add((heading, "Sin nombres ni montos por unidad."));
                    break;
                case "pqrs" when r.Pqrs is { } q:
                    rows.Add(($"{heading} | Radicadas", q.Filed.ToString(Co)));
                    rows.Add(($"{heading} | Respuesta promedio", q.AverageBusinessDays is { } d ? (d == 1 ? "1 día hábil" : $"{d} días hábiles") : "Sin respuestas"));
                    rows.Add(($"{heading} | Sin respuesta", q.Unanswered.ToString(Co)));
                    rows.Add(($"{heading} | Vencidas", q.Overdue.ToString(Co)));
                    rows.Add(($"{heading} | Por tipo", string.Join(", ", q.ByCategory.Select(x => $"{x.Label} {x.Count}"))));
                    break;
                case "zonas" when r.Zones is { } z:
                    rows.Add(($"{heading} | Reservas por zona", string.Join(", ", z.Select(x => $"{x.Label} {x.Count}"))));
                    break;
                case "gastos" when r.Expenses is { } g:
                    rows.Add(($"{heading} | Total de gastos", DocumentFormat.Money(g.Total)));
                    rows.Add(($"{heading} | Por categoría", string.Join(", ", g.ByCategory.Select(x => $"{x.Label} {DocumentFormat.Money(x.Amount)}"))));
                    if (g is { Budgeted: { } budgeted, ExecutionPercent: { } executed })
                        rows.Add(($"{heading} | Ejecución del presupuesto", $"{executed} % de {DocumentFormat.Money(budgeted)}"));
                    break;
                case "accesos" when r.Access is { } a:
                    rows.Add(($"{heading} | Visitantes", a.Visitors.ToString("#,0", Co)));
                    rows.Add(($"{heading} | Entradas de vehículos", a.VehicleEntries.ToString("#,0", Co)));
                    rows.Add(($"{heading} | Encomiendas", a.Parcels.ToString("#,0", Co)));
                    break;
                default:
                    rows.Add((heading, none));
                    break;
            }
            if (notes.TryGetValue(key, out var note) && !string.IsNullOrWhiteSpace(note))
                rows.Add(($"{heading} | Nota para la asamblea", note.Trim()));
        }
        rows.Add(("Aviso", "Es un resumen de gestión y no reemplaza los estados financieros del contador."));

        var bytes = pdf.Render(new PdfDocumentSpec("Informe de asamblea", $"{loaded.Value!.Name}, {period}", rows));
        var name = wholeYear ? from[..4] : $"{from}-a-{to}";
        return Result.Success(new GeneratedFile(bytes, $"informe-asamblea-{name}.pdf"));
    }
}
