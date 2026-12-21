using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Reports;
using Rexi.Application.Residential;
using Rexi.Domain.Expenses;
using Rexi.Domain.Finance;

namespace Rexi.Application.Expenses;

/// <summary>Meses AAAA-MM de un rango, ambos incluidos.</summary>
internal static class Months
{
    public static IEnumerable<string> Between(string from, string to)
    {
        FeePeriod.TryParse(from, out var a);
        FeePeriod.TryParse(to, out var b);
        for (var d = new DateOnly(a.Year, a.Month, 1); d <= new DateOnly(b.Year, b.Month, 1); d = d.AddMonths(1)) yield return $"{d.Year:D4}-{d.Month:D2}";
    }

    public static string Of(DateOnly d) => $"{d.Year:D4}-{d.Month:D2}";
}

/// <summary>Gastos por mes y categoría contra el recaudo del mismo periodo, y el fondo de reserva si está configurado.</summary>
public sealed record GetExpenseReportQuery(Guid ComplexId, string? From, string? To) : IRequest<Result<ExpenseReportDto>>;

public sealed class GetExpenseReportValidator : AbstractValidator<GetExpenseReportQuery>
{
    public GetExpenseReportValidator() => ReportPeriod.Rules(this, x => x.From, x => x.To);
}

public sealed class GetExpenseReportHandler(IExpenseRepository repo, IAssemblyReportSource source, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetExpenseReportQuery, Result<ExpenseReportDto>>
{
    public async Task<Result<ExpenseReportDto>> Handle(GetExpenseReportQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ExpenseReportDto>(access.Error!);
        string from = r.From!, to = r.To!;
        FeePeriod.TryParse(from, out var f);
        FeePeriod.TryParse(to, out var t);
        var names = (await ExpenseView.CategoriesAsync(repo, r.ComplexId, clock, ct)).ToDictionary(c => c.Id, c => c.Name);
        var facts = await repo.FactsAsync(r.ComplexId, new DateOnly(f.Year, f.Month, 1), new DateOnly(t.Year, t.Month, 1).AddMonths(1).AddDays(-1), ct);
        var fees = await source.SentFeesAsync(r.ComplexId, ct);
        var payments = await source.PaymentsAsync(r.ComplexId, ct);

        IReadOnlyList<CategoryAmountDto> ByCategory(IEnumerable<ExpenseFact> x) =>
            x.GroupBy(e => e.CategoryId).Select(g => new CategoryAmountDto(g.Key, names.GetValueOrDefault(g.Key, ""), g.Sum(e => e.Amount))).OrderBy(c => c.Category).ToList();

        var byMonth = facts.ToLookup(e => Months.Of(e.Date));
        var months = Months.Between(from, to).Select(m =>
        {
            var inMonth = byMonth[m].ToList();
            return new ExpenseMonthDto(m, inMonth.Sum(e => e.Amount), AssemblyReportBuilder.Collection(fees, payments, m, m).Collected, ByCategory(inMonth));
        }).ToList();

        return Result.Success(new ExpenseReportDto(
            from, to, months, ByCategory(facts), months.Sum(m => m.Total), months.Sum(m => m.Collected),
            await ReserveAsync(r.ComplexId, from, to, fees, payments, ct)));
    }

    /// <summary>Sin configurar, no hay sección. El saldo acumula desde el primer mes con datos del conjunto, no solo desde el rango.</summary>
    private async Task<ReserveFundReportDto?> ReserveAsync(Guid complexId, string from, string to, IReadOnlyList<Fee> fees, IReadOnlyList<Payment> payments, CancellationToken ct)
    {
        if (await repo.ReserveFundAsync(complexId, ct) is not { } setting) return null;
        var first = fees.Select(x => x.Period)
            .Concat(payments.Where(p => p.Status == PaymentStatus.Applied).Select(p => Months.Of(p.PaidOn)))
            .Append(from).Min(StringComparer.Ordinal)!;
        decimal balance = 0;
        var rows = new List<ReserveMonthDto>();
        foreach (var m in Months.Between(first, to))
        {
            var contribution = setting.Kind == ReserveFundKind.Percent
                ? FeeCalculator.Pesos(AssemblyReportBuilder.Collection(fees, payments, m, m).Collected * setting.Value / 100m)
                : setting.Value;
            balance += contribution;
            if (ReportPeriod.In(m, from, to)) rows.Add(new ReserveMonthDto(m, contribution, balance));
        }
        return new ReserveFundReportDto(setting.Kind.ToString().ToLowerInvariant(), setting.Value, rows, balance);
    }
}
