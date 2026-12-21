using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Knowledge;
using Rexi.Domain.Knowledge;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Knowledge;

public sealed class KnowledgeRepository(RexiDbContext db) : IKnowledgeRepository
{
    public void Add(KnowledgeDocument document) => db.KnowledgeDocuments.Add(document);
    public void Add(DocumentVersion version) => db.DocumentVersions.Add(version);

    public Task<KnowledgeDocument?> GetAsync(Guid id, CancellationToken ct) => db.KnowledgeDocuments.Include(d => d.Versions).FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<KnowledgeDocument>> ListAsync(Guid complexId, CancellationToken ct) =>
        await db.KnowledgeDocuments.AsNoTracking().Include(d => d.Versions).Where(d => d.ComplexId == complexId).OrderByDescending(d => d.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<KnowledgeDocument>> ListVisibleAsync(IReadOnlyCollection<Guid> complexIds, CancellationToken ct) =>
        await db.KnowledgeDocuments.AsNoTracking().Include(d => d.Versions).Where(d => complexIds.Contains(d.ComplexId) && !d.Retired).ToListAsync(ct);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Esto cambió mientras lo actualizabas. Actualiza la lista.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Se estaba subiendo otra versión al mismo tiempo. Intenta de nuevo.");
        }
    }
}
