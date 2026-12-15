using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Finance;

public sealed class FinanceRepository(RexiDbContext db) : IFinanceRepository
{
    public async Task<IReadOnlyList<Fee>> GetFeesAsync(Guid complexId, string period, bool includeVoided, CancellationToken ct) =>
        await db.Fees
            .Where(f => f.ComplexId == complexId && f.Period == period && (includeVoided || f.Status != FeeStatus.Voided))
            .ToListAsync(ct);

    public void AddFees(IEnumerable<Fee> fees) => db.Fees.AddRange(fees);

    public async Task<IReadOnlyList<Payment>> GetPaymentsForUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Payments.Where(p => p.UnitId == unitId && p.Status != PaymentStatus.Voided).OrderBy(p => p.CreatedAt).ToListAsync(ct);

    public void AddPayment(Payment payment) => db.Payments.Add(payment);

    public async Task<IReadOnlyList<Payment>> GetAllPaymentsForUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Payments.Where(p => p.UnitId == unitId).OrderBy(p => p.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Payment>> GetPaymentsInValidationAsync(Guid complexId, CancellationToken ct) =>
        await db.Payments.Where(p => p.ComplexId == complexId && p.Status == PaymentStatus.InValidation).OrderBy(p => p.CreatedAt).ToListAsync(ct);

    public Task<Payment?> GetPaymentAsync(Guid complexId, Guid paymentId, CancellationToken ct) =>
        db.Payments.FirstOrDefaultAsync(p => p.ComplexId == complexId && p.Id == paymentId, ct);

    public async Task<HashSet<string>> GetAppliedReferencesAsync(Guid complexId, CancellationToken ct) =>
        (await db.Payments.Where(p => p.ComplexId == complexId && p.Status == PaymentStatus.Applied && p.Reference != null)
            .Select(p => p.Reference!).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<Fee>> GetFeesByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return await db.Fees.Where(f => list.Contains(f.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Fee>> GetSentFeesForUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Fees.Where(f => f.UnitId == unitId && f.Status == FeeStatus.Sent).OrderByDescending(f => f.Period).ToListAsync(ct);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Alguien más cambió las cuotas al mismo tiempo. Revisa y vuelve a intentarlo.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Dos «Generar» a la vez: el índice único (unidad, mes) deja pasar solo uno.
            throw new ConflictException("Las cuotas de este mes ya se están generando. Revisa en un momento.");
        }
    }
}
