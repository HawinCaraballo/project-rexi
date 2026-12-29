using Microsoft.EntityFrameworkCore;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Expenses;
using Rexi.Domain.Expenses;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Expenses;

public sealed class ExpenseRepository(RexiDbContext db) : IExpenseRepository
{
    public async Task<IReadOnlyList<ExpenseCategory>> CategoriesAsync(Guid complexId, CancellationToken ct) =>
        await db.ExpenseCategories.Where(c => c.ComplexId == complexId).OrderBy(c => c.Name).ToListAsync(ct);

    public void Add(ExpenseCategory category) => db.ExpenseCategories.Add(category);

    // La pantalla de gastos pide la lista y las categorías a la vez. Una sola sentencia, siempre en el mismo orden:
    // la segunda petición espera a la primera y no inserta, en vez de bloquearse entre sí.
    public Task AddMissingCategoriesAsync(Guid complexId, IReadOnlyList<string> names, DateTimeOffset now, CancellationToken ct)
    {
        var sorted = names.Order(StringComparer.Ordinal).ToArray();
        var ids = sorted.Select(_ => Guid.CreateVersion7()).ToArray();
        return db.Database.ExecuteSqlAsync($"""
            INSERT INTO expenses.expense_categories (id, complex_id, name, created_at)
            SELECT n.id, {complexId}, n.name, {now} FROM unnest({ids}, {sorted}) WITH ORDINALITY AS n(id, name, position) ORDER BY n.position
            ON CONFLICT (complex_id, name) DO NOTHING
            """, ct);
    }

    public void Add(Expense expense) => db.Expenses.Add(expense);

    public void Add(ExpenseEvent e) => db.ExpenseEvents.Add(e);

    public Task<Expense?> GetAsync(Guid id, CancellationToken ct) => db.Expenses.Include(x => x.Events).FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<(IReadOnlyList<Expense> Rows, int Total, decimal ActiveSum)> ListAsync(
        Guid complexId, string? month, Guid? categoryId, ExpenseStatus? status, int page, int pageSize, CancellationToken ct)
    {
        var q = db.Expenses.AsNoTracking().Where(x => x.ComplexId == complexId);
        if (month is not null)
        {
            var from = DateOnly.ParseExact(month + "-01", "yyyy-MM-dd");
            var to = from.AddMonths(1);
            q = q.Where(x => x.ExpenseDate >= from && x.ExpenseDate < to);
        }
        if (categoryId is { } c) q = q.Where(x => x.CategoryId == c);
        if (status is { } s) q = q.Where(x => x.Status == s);
        var total = await q.CountAsync(ct);
        var sum = await q.Where(x => x.Status == ExpenseStatus.Active).SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
        // Orden estable y único: la fecha sola repite o salta filas entre páginas.
        var rows = await q.OrderByDescending(x => x.ExpenseDate).ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (rows, total, sum);
    }

    public async Task<IReadOnlyList<ExpenseFact>> FactsAsync(Guid complexId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await db.Expenses.AsNoTracking()
            .Where(x => x.ComplexId == complexId && x.Status == ExpenseStatus.Active && x.ExpenseDate >= from && x.ExpenseDate <= to)
            .Select(x => new ExpenseFact(x.ExpenseDate, x.CategoryId, x.Amount)).ToListAsync(ct);

    public async Task<IReadOnlyList<BudgetLine>> BudgetAsync(Guid complexId, int year, CancellationToken ct) =>
        await db.BudgetLines.Where(l => l.ComplexId == complexId && l.Year == year).ToListAsync(ct);

    public void Add(BudgetLine line) => db.BudgetLines.Add(line);

    public void Remove(BudgetLine line) => db.BudgetLines.Remove(line);

    public Task<ReserveFundSetting?> ReserveFundAsync(Guid complexId, CancellationToken ct) =>
        db.ReserveFundSettings.FirstOrDefaultAsync(s => s.ComplexId == complexId, ct);

    public void Add(ReserveFundSetting setting) => db.ReserveFundSettings.Add(setting);

    public void Remove(ReserveFundSetting setting) => db.ReserveFundSettings.Remove(setting);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra edición o anulación se adelantó sobre el mismo gasto (xmin).
            throw new ConflictException("Este gasto cambió mientras lo editabas. Actualiza la página.");
        }
    }
}
