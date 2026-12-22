using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using Rexi.Application.Knowledge;
using Rexi.Domain.Knowledge;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Knowledge;

public sealed class AssistantRepository(RexiDbContext db) : IAssistantRepository
{
    /// <summary>Si el proceso muere a mitad de camino, la versión vuelve a estar disponible después de este tiempo.</summary>
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);

    public async Task<VersionToIndex?> ClaimNextAsync(string model, DateTimeOffset now, CancellationToken ct)
    {
        while (true)
        {
            var next = await (
                from v in db.DocumentVersions.AsNoTracking()
                join d in db.KnowledgeDocuments.AsNoTracking() on v.DocumentId equals d.Id
                where v.Current && !d.Retired && (v.NextIndexAt == null || v.NextIndexAt <= now)
                    && (v.Index == IndexStatus.Pending || (v.Index == IndexStatus.Ready && v.IndexedWith != model))
                orderby v.UploadedAt
                select new { v.Id, v.DocumentId, d.ComplexId, d.Title, v.Label, v.FileKey, v.IndexAttempts }).FirstOrDefaultAsync(ct);
            if (next is null) return null;

            // Quien logra moverle la hora se la queda; si otro llegó primero, se busca la siguiente.
            var mine = await db.DocumentVersions
                .Where(v => v.Id == next.Id && v.IndexAttempts == next.IndexAttempts && (v.NextIndexAt == null || v.NextIndexAt <= now))
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.NextIndexAt, now + Lease).SetProperty(v => v.IndexAttempts, next.IndexAttempts + 1), ct);
            if (mine == 1) return new VersionToIndex(next.Id, next.DocumentId, next.ComplexId, next.Title, next.Label, next.FileKey, next.IndexAttempts + 1);
        }
    }

    public async Task SaveIndexAsync(VersionToIndex version, IReadOnlyList<DocumentChunk> chunks, IReadOnlyList<float[]> vectors, string model, DateTimeOffset now, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.DocumentChunks.Where(c => c.DocumentId == version.DocumentId).ExecuteDeleteAsync(ct);
        for (var i = 0; i < chunks.Count; i++)
            db.Add(chunks[i]).Property(RexiDbContext.EmbeddingColumn).CurrentValue = new Vector(vectors[i]);
        await db.SaveChangesAsync(ct);
        await db.DocumentVersions.Where(v => v.Id == version.VersionId).ExecuteUpdateAsync(s => s
            .SetProperty(v => v.Index, IndexStatus.Ready).SetProperty(v => v.IndexedAt, now).SetProperty(v => v.IndexedWith, model)
            .SetProperty(v => v.NextIndexAt, (DateTimeOffset?)null).SetProperty(v => v.IndexAttempts, 0), ct);
        await tx.CommitAsync(ct);
        // Los fragmentos de un documento largo no se quedan en memoria mientras se indexa el siguiente.
        db.ChangeTracker.Clear();
    }

    public Task MarkUnreadableAsync(Guid versionId, DateTimeOffset now, CancellationToken ct) =>
        db.DocumentVersions.Where(v => v.Id == versionId).ExecuteUpdateAsync(s => s
            .SetProperty(v => v.Index, IndexStatus.Unreadable).SetProperty(v => v.IndexedAt, now).SetProperty(v => v.NextIndexAt, (DateTimeOffset?)null), ct);

    public Task PostponeAsync(Guid versionId, DateTimeOffset until, CancellationToken ct)
    {
        // Si falló al guardar, lo que quedó a medias no debe volver a intentarse con la siguiente versión.
        db.ChangeTracker.Clear();
        return db.DocumentVersions.Where(v => v.Id == versionId).ExecuteUpdateAsync(s => s.SetProperty(v => v.NextIndexAt, until), ct);
    }

    public async Task<IReadOnlyList<FoundChunk>> SearchAsync(Guid complexId, float[] question, string model, int take, CancellationToken ct)
    {
        var q = new Vector(question);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // El índice HNSW busca entre todos los conjuntos y filtra después: sin esto podría devolver menos fragmentos de los que hay
        // (o ninguno) para un conjunto pequeño. Requiere pgvector 0.8 o superior.
        await db.Database.ExecuteSqlRawAsync("SET LOCAL hnsw.iterative_scan = strict_order", ct);
        var found = await (
            from c in db.DocumentChunks.AsNoTracking()
            join v in db.DocumentVersions on c.VersionId equals v.Id
            join d in db.KnowledgeDocuments on c.DocumentId equals d.Id
            where c.ComplexId == complexId && d.ComplexId == complexId && !d.Retired && v.Current && v.Index == IndexStatus.Ready && v.IndexedWith == model
            orderby EF.Property<Vector>(c, RexiDbContext.EmbeddingColumn).CosineDistance(q)
            select new { c.DocumentId, d.Title, v.Label, c.Section, c.Page, c.Text, Distance = EF.Property<Vector>(c, RexiDbContext.EmbeddingColumn).CosineDistance(q) })
            .Take(take).ToListAsync(ct);
        await tx.CommitAsync(ct);
        return found.Select(f => new FoundChunk(f.DocumentId, f.Title, f.Label, f.Section, f.Page, f.Text, 1 - f.Distance)).ToList();
    }

    public Task<int> UsedTodayAsync(Guid userId, DateOnly day, CancellationToken ct) =>
        db.AssistantUsages.Where(u => u.UserId == userId && u.Day == day).Select(u => u.Questions).FirstOrDefaultAsync(ct);

    // Una sola sentencia: dos preguntas a la vez no pasan del límite.
    public async Task<bool> TakeQuestionAsync(Guid userId, DateOnly day, int limit, CancellationToken ct) =>
        limit > 0 && await db.Database.ExecuteSqlAsync($"""
            INSERT INTO knowledge.assistant_usage AS u (user_id, day, questions, input_tokens, output_tokens) VALUES ({userId}, {day}, 1, 0, 0)
            ON CONFLICT (user_id, day) DO UPDATE SET questions = u.questions + 1 WHERE u.questions < {limit}
            """, ct) == 1;

    public Task ReturnQuestionAsync(Guid userId, DateOnly day, CancellationToken ct) =>
        db.AssistantUsages.Where(u => u.UserId == userId && u.Day == day && u.Questions > 0).ExecuteUpdateAsync(s => s.SetProperty(u => u.Questions, u => u.Questions - 1), ct);

    public Task AddTokensAsync(Guid userId, DateOnly day, int input, int output, CancellationToken ct) =>
        db.AssistantUsages.Where(u => u.UserId == userId && u.Day == day).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.InputTokens, u => u.InputTokens + input).SetProperty(u => u.OutputTokens, u => u.OutputTokens + output), ct);

    public async Task AddUnansweredAsync(UnansweredQuestion question, CancellationToken ct)
    {
        db.UnansweredQuestions.Add(question);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<UnansweredQuestion>> ListUnansweredAsync(Guid complexId, int take, CancellationToken ct) =>
        await db.UnansweredQuestions.AsNoTracking().Where(q => q.ComplexId == complexId).OrderByDescending(q => q.AskedOn).ThenBy(q => q.Id).Take(take).ToListAsync(ct);
}
