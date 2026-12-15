using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Common;

namespace Rexi.Infrastructure.Persistence;

/// <summary>Llena CreatedAt/UpdatedAt y CreatedBy/UpdatedBy de toda entidad auditable al guardar.</summary>
public sealed class AuditInterceptor(TimeProvider clock, ICurrentUser? user = null) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is { } db) Stamp(db);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } db) Stamp(db);
        return base.SavingChanges(eventData, result);
    }

    private void Stamp(DbContext db)
    {
        var now = clock.GetUtcNow();
        var userId = user?.UserId;
        foreach (var entry in db.ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy ??= userId;
            }
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedBy = userId;
            }
        }
    }
}
