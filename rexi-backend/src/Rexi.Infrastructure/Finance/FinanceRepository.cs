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


    public void AddPayment(Payment payment) => db.Payments.Add(payment);

    public async Task<int> NextReceiptNumberAsync(Guid complexId, CancellationToken ct) =>
        (await db.Payments.Where(p => p.ComplexId == complexId).MaxAsync(p => p.ReceiptNumber, ct) ?? 0) + 1;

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

    public void AddExtraordinaryCharge(ExtraordinaryCharge charge, IEnumerable<ExtraordinaryChargeShare> shares)
    {
        db.ExtraordinaryCharges.Add(charge);
        db.ExtraordinaryChargeShares.AddRange(shares);
    }

    public void AddExtraordinaryShares(IEnumerable<ExtraordinaryChargeShare> shares) => db.ExtraordinaryChargeShares.AddRange(shares);

    public void RemoveExtraordinaryShares(IEnumerable<ExtraordinaryChargeShare> shares) => db.ExtraordinaryChargeShares.RemoveRange(shares);

    public async Task<IReadOnlyList<ExtraordinaryCharge>> GetExtraordinaryChargesAsync(Guid complexId, CancellationToken ct) =>
        await db.ExtraordinaryCharges.Where(c => c.ComplexId == complexId)
            .OrderByDescending(c => c.ChargeDate).ThenByDescending(c => c.CreatedAt).ThenBy(c => c.Id).ToListAsync(ct);

    public Task<ExtraordinaryCharge?> GetExtraordinaryChargeAsync(Guid complexId, Guid id, CancellationToken ct) =>
        db.ExtraordinaryCharges.FirstOrDefaultAsync(c => c.ComplexId == complexId && c.Id == id, ct);

    public async Task<IReadOnlyList<ExtraordinaryChargeShare>> GetSharesOfChargesAsync(IEnumerable<Guid> chargeIds, CancellationToken ct)
    {
        var ids = chargeIds.Distinct().ToList();
        return await db.ExtraordinaryChargeShares.Where(s => ids.Contains(s.ChargeId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<(ExtraordinaryChargeShare Share, string ChargeName)>> GetPendingSharesAsync(Guid complexId, FeePeriod period, CancellationToken ct)
    {
        var from = new DateOnly(period.Year, period.Month, 1);
        var to = from.AddMonths(1);
        var rows = await db.ExtraordinaryChargeShares
            .Join(db.ExtraordinaryCharges, s => s.ChargeId, c => c.Id, (s, c) => new { Share = s, Charge = c })
            .Where(x => x.Charge.ComplexId == complexId && x.Charge.Status == ExtraordinaryChargeStatus.Active
                && x.Share.FeeId == null && x.Charge.ChargeDate >= from && x.Charge.ChargeDate < to)
            .Select(x => new { x.Share, x.Charge.Name })
            .ToListAsync(ct);
        return rows.Select(r => (r.Share, r.Name)).ToList();
    }

    public async Task<IReadOnlyList<(ExtraordinaryChargeShare Share, string ChargeName)>> GetSharesByFeeIdsAsync(IEnumerable<Guid> feeIds, CancellationToken ct)
    {
        var ids = feeIds.Distinct().ToList();
        var rows = await db.ExtraordinaryChargeShares
            .Join(db.ExtraordinaryCharges, s => s.ChargeId, c => c.Id, (s, c) => new { Share = s, c.Name })
            .Where(x => x.Share.FeeId != null && ids.Contains(x.Share.FeeId.Value))
            .ToListAsync(ct);
        return rows.Select(r => (r.Share, r.Name)).ToList();
    }

    public async Task<IReadOnlyList<LateInterestSetting>> GetLateInterestSettingsAsync(Guid complexId, CancellationToken ct) =>
        await db.LateInterestSettings.AsNoTracking().Where(s => s.ComplexId == complexId).OrderBy(s => s.StartsOn).ThenBy(s => s.CreatedAt).ToListAsync(ct);

    public void AddLateInterestSetting(LateInterestSetting setting) => db.LateInterestSettings.Add(setting);

    public async Task<IReadOnlyList<LateInterestLine>> GetLateInterestLinesAsync(Guid complexId, Guid? unitId, CancellationToken ct) =>
        await db.LateInterestLines.AsNoTracking().Where(l => l.ComplexId == complexId && (unitId == null || l.UnitId == unitId)).ToListAsync(ct);

    public void AddLateInterestLines(IEnumerable<LateInterestLine> lines) => db.LateInterestLines.AddRange(lines);

    public async Task ReleaseLateInterestAsync(IEnumerable<Guid> feeIds, CancellationToken ct)
    {
        var ids = feeIds.ToList();
        db.LateInterestLines.RemoveRange(await db.LateInterestLines.Where(l => ids.Contains(l.FeeId)).ToListAsync(ct));
    }

    public async Task<IReadOnlyList<Fee>> GetSentFeesForComplexAsync(Guid complexId, CancellationToken ct) =>
        await db.Fees.AsNoTracking().Where(f => f.ComplexId == complexId && f.Status == FeeStatus.Sent).ToListAsync(ct);

    public async Task<IReadOnlyList<Payment>> GetPaymentsForComplexAsync(Guid complexId, CancellationToken ct) =>
        await db.Payments.AsNoTracking().Where(p => p.ComplexId == complexId).OrderBy(p => p.CreatedAt).ToListAsync(ct);

    public async Task<HashSet<(Guid FeeId, PaymentReminderKind Kind)>> GetRemindersAsync(IReadOnlyCollection<Guid> feeIds, CancellationToken ct) =>
        (await db.PaymentReminders.AsNoTracking().Where(r => feeIds.Contains(r.FeeId)).Select(r => new { r.FeeId, r.Kind }).ToListAsync(ct))
            .Select(r => (r.FeeId, r.Kind)).ToHashSet();

    public void AddReminder(PaymentReminder reminder) => db.PaymentReminders.Add(reminder);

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
