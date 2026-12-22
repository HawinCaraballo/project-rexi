using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Finance;

public sealed class PaymentIntentRepository(RexiDbContext db) : IPaymentIntentRepository
{
    public void Add(PaymentIntent intent) => db.PaymentIntents.Add(intent);

    public Task<PaymentIntent?> FindAsync(string reference, CancellationToken ct) => db.PaymentIntents.FirstOrDefaultAsync(i => i.Reference == reference, ct);

    public Task<PaymentIntent?> FindPendingAsync(Guid unitId, Guid userId, CancellationToken ct) =>
        db.PaymentIntents.AsNoTracking().Where(i => i.UnitId == unitId && i.UserId == userId && i.Status == PaymentIntentStatus.Pending)
            .OrderByDescending(i => i.CreatedAt).FirstOrDefaultAsync(ct);

    public Task<PaymentIntent?> NextToCheckAsync(DateTimeOffset now, CancellationToken ct) =>
        db.PaymentIntents.Where(i => i.NextCheckAt != null && i.NextCheckAt <= now).OrderBy(i => i.NextCheckAt).FirstOrDefaultAsync(ct);

    public async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (Exception e) when (e is DbUpdateConcurrencyException or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
