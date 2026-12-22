using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Knowledge;

namespace Rexi.Application.Knowledge;

/// <summary>Prepara para el bot las versiones vigentes que falten: lee el PDF, lo parte y guarda sus vectores. Devuelve cuántas dejó listas.</summary>
public sealed record IndexPendingDocumentsCommand : IRequest<int>;

public sealed class IndexPendingDocumentsHandler(
    IAssistantRepository repo, IEmbeddingService embeddings, IPdfTextReader reader, IStorageService storage, TimeProvider clock, ILogger<IndexPendingDocumentsHandler> logger)
    : IRequestHandler<IndexPendingDocumentsCommand, int>
{
    private const int MaxPerRun = 10;
    /// <summary>Fragmentos por llamada a la IA.</summary>
    private const int Batch = 50;

    public async Task<int> Handle(IndexPendingDocumentsCommand r, CancellationToken ct)
    {
        if (!embeddings.Available) return 0;
        var ready = 0;
        for (var i = 0; i < MaxPerRun; i++)
        {
            var version = await repo.ClaimNextAsync(embeddings.Model, clock.GetUtcNow(), ct);
            if (version is null) break;
            try
            {
                if (await IndexAsync(version, ct)) ready++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Falló la IA o el almacenamiento, no el documento: sigue pendiente y se reintenta cada vez más espaciado, hasta una hora.
                var wait = TimeSpan.FromMinutes(Math.Min(60, Math.Pow(2, Math.Min(version.Attempts, 6))));
                await repo.PostponeAsync(version.VersionId, clock.GetUtcNow() + wait, ct);
                logger.LogWarning(ex, "No se pudo indexar la versión {VersionId} (intento {Attempt}); se reintenta en {Minutes} min", version.VersionId, version.Attempts, wait.TotalMinutes);
                // Si la IA está caída, las demás fallarían igual.
                if (ex is AssistantUnavailableException) break;
            }
        }
        return ready;
    }

    private async Task<bool> IndexAsync(VersionToIndex v, CancellationToken ct)
    {
        await using var file = await storage.OpenAsync(v.FileKey, ct) ?? throw new InvalidOperationException("El archivo no está en el almacenamiento");
        using var pdf = new MemoryStream();
        await file.CopyToAsync(pdf, ct);
        pdf.Position = 0;

        var pages = reader.ReadPages(pdf);
        var parts = pages is not null && DocumentChunker.IsReadable(pages) ? DocumentChunker.Split(pages) : [];
        if (parts.Count == 0)
        {
            await repo.MarkUnreadableAsync(v.VersionId, clock.GetUtcNow(), ct);
            return false;
        }

        var vectors = new List<float[]>(parts.Count);
        foreach (var batch in parts.Chunk(Batch))
            vectors.AddRange(await embeddings.EmbedDocumentsAsync($"{v.Title} {v.Label}", batch.Select(p => p.Text).ToList(), ct));

        var chunks = parts.Select((p, n) => new DocumentChunk
        {
            ComplexId = v.ComplexId, DocumentId = v.DocumentId, VersionId = v.VersionId, Position = n, Page = p.Page, Section = p.Section, Text = p.Text,
        }).ToList();
        await repo.SaveIndexAsync(v, chunks, vectors, embeddings.Model, clock.GetUtcNow(), ct);
        return true;
    }
}
