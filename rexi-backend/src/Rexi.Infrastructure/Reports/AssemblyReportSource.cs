using Microsoft.EntityFrameworkCore;
using Rexi.Application.Reports;
using Rexi.Domain.Bookings;
using Rexi.Domain.Finance;
using Rexi.Domain.Gate;
using Rexi.Domain.Parcels;
using Rexi.Domain.Pqrs;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Reports;

/// <summary>Lecturas sin seguimiento para el informe de asamblea; el handler agrega todo en memoria.</summary>
public sealed class AssemblyReportSource(RexiDbContext db) : IAssemblyReportSource
{
    public async Task<IReadOnlyList<Fee>> SentFeesAsync(Guid complexId, CancellationToken ct) =>
        await db.Fees.AsNoTracking().Where(f => f.ComplexId == complexId && f.Status == FeeStatus.Sent).ToListAsync(ct);

    public async Task<IReadOnlyList<Payment>> PaymentsAsync(Guid complexId, CancellationToken ct) =>
        await db.Payments.AsNoTracking().Where(p => p.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<PqrsCase>> PqrsAsync(Guid complexId, CancellationToken ct) =>
        await db.PqrsCases.AsNoTracking().Include(p => p.Events).Where(p => p.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<BookingZone>> ZonesAsync(Guid complexId, CancellationToken ct) =>
        await db.BookingZones.AsNoTracking().Where(z => z.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> BookingsAsync(Guid complexId, CancellationToken ct) =>
        await db.Bookings.AsNoTracking().Where(b => b.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<GateEvent>> GateEventsAsync(Guid complexId, CancellationToken ct) =>
        await db.GateEvents.AsNoTracking().Where(e => e.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<ExpenseFact>> ExpensesAsync(Guid complexId, CancellationToken ct) =>
        await (from e in db.Expenses.AsNoTracking()
               join c in db.ExpenseCategories.AsNoTracking() on e.CategoryId equals c.Id
               where e.ComplexId == complexId && e.Status == Rexi.Domain.Expenses.ExpenseStatus.Active
               select new ExpenseFact(e.ExpenseDate, c.Name, e.Amount)).ToListAsync(ct);

    public async Task<IReadOnlyList<BudgetFact>> BudgetAsync(Guid complexId, CancellationToken ct) =>
        await db.BudgetLines.AsNoTracking().Where(l => l.ComplexId == complexId).Select(l => new BudgetFact(l.Year, l.Amount)).ToListAsync(ct);

    public async Task<IReadOnlyList<Parcel>> ParcelsAsync(Guid complexId, CancellationToken ct) =>
        await db.Parcels.AsNoTracking().Where(p => p.ComplexId == complexId).ToListAsync(ct);
}
