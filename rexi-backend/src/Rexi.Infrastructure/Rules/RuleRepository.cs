using Microsoft.EntityFrameworkCore;
using Rexi.Application.Rules;
using Rexi.Domain.Rules;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Rules;

public sealed class RuleRepository(RexiDbContext db) : IRuleRepository
{
    public async Task<IReadOnlyList<ComplexRuleSetting>> SettingsAsync(Guid complexId, CancellationToken ct) =>
        await db.RuleSettings.Where(s => s.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<RuleChange>> HistoryAsync(Guid complexId, CancellationToken ct) =>
        await db.RuleChanges.AsNoTracking().Where(c => c.ComplexId == complexId).ToListAsync(ct);

    public void Add(ComplexRuleSetting setting) => db.RuleSettings.Add(setting);

    public void Add(RuleChange change) => db.RuleChanges.Add(change);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
