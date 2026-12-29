using Rexi.Application.Common;
using Rexi.Domain.Knowledge;

namespace Rexi.Application.Knowledge;

// Biblioteca de documentos del conjunto (openspec/changes/chatbot-reglamento; *Supuesto* hasta que el CEO apruebe el alcance).

public interface IKnowledgeRepository
{
    void Add(KnowledgeDocument document);
    void Add(DocumentVersion version);

    /// <summary>Con todas sus versiones.</summary>
    Task<KnowledgeDocument?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Los documentos del conjunto (retirados incluidos), con sus versiones, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<KnowledgeDocument>> ListAsync(Guid complexId, CancellationToken ct);

    /// <summary>Los documentos no retirados de esos conjuntos, con sus versiones.</summary>
    Task<IReadOnlyList<KnowledgeDocument>> ListVisibleAsync(IReadOnlyCollection<Guid> complexIds, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record DocumentRowDto(
    Guid Id, string Title, DocumentKind Kind, string Version, DateOnly EffectiveFrom, string FileName, long SizeBytes, DateTimeOffset UploadedAt, bool Retired, int Versions, IndexStatus Index);

public sealed record DocumentVersionDto(Guid Id, string Version, DateOnly EffectiveFrom, string FileName, long SizeBytes, DateTimeOffset UploadedAt, string UploadedBy, bool Current, IndexStatus Index);

public sealed record DocumentDetailDto(DocumentRowDto Document, IReadOnlyList<DocumentVersionDto> Versions);

/// <summary>Lo que ve el residente: solo lo vigente.</summary>
public sealed record MyDocumentDto(Guid Id, string Title, DocumentKind Kind, string Version, DateOnly EffectiveFrom, long SizeBytes);

public static class DocumentErrors
{
    public const long MaxBytes = 20 * 1024 * 1024;

    public static readonly Error NotFound = new(ErrorKind.NotFound, "Este documento no existe. Actualiza la lista.");
    public static readonly Error Retired = new(ErrorKind.Conflict, "Este documento está retirado. Actualiza la lista.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Actualiza la página.");
    public static readonly Error AlreadyRetired = new(ErrorKind.Conflict, "Este documento ya está retirado. Actualiza la lista.");
}
