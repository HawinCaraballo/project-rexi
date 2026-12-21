using Rexi.Domain.Common;

namespace Rexi.Domain.Knowledge;

// Biblioteca de documentos del conjunto (openspec/changes/chatbot-reglamento; *Supuesto* hasta que el CEO apruebe el alcance).
// La indexación y el bot esperan al proveedor de IA y a pgvector (*Dato pendiente*); aquí solo está la biblioteca.

public enum DocumentKind
{
    Regulation,
    Manual,
    Minutes,
    Other,
}

/// <summary>Una versión del archivo. Solo una por documento es la vigente; las anteriores quedan en el historial.</summary>
public sealed class DocumentVersion : BaseEntity
{
    public Guid DocumentId { get; init; }
    /// <summary>Como la nombra la administración («v3», «2026»).</summary>
    public required string Label { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public required string FileKey { get; init; }
    public required string FileName { get; init; }
    public long SizeBytes { get; init; }
    public DateTimeOffset UploadedAt { get; init; }
    public required string UploadedBy { get; init; }
    public bool Current { get; set; } = true;
}

/// <summary>
/// Documento del conjunto (reglamento, manual de convivencia, acta). Una versión nueva pasa a vigente y deja la anterior en el
/// historial; retirado, ya no lo ven los residentes. <c>xmin</c> evita dos cambios a la vez (409).
/// </summary>
public sealed class KnowledgeDocument : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public required string Title { get; set; }
    public DocumentKind Kind { get; set; }
    public bool Retired { get; private set; }
    public DateTimeOffset? RetiredAt { get; private set; }
    public List<DocumentVersion> Versions { get; init; } = [];

    public DocumentVersion? CurrentVersion => Versions.FirstOrDefault(v => v.Current);

    /// <summary>La versión nueva queda vigente y la anterior pasa al historial. Null si el documento está retirado.</summary>
    public bool Supersede(DateTimeOffset now)
    {
        if (Retired) return false;
        foreach (var v in Versions.Where(v => v.Current)) v.Current = false;
        UpdatedAt = now;
        return true;
    }

    public bool Retire(DateTimeOffset now)
    {
        if (Retired) return false;
        Retired = true;
        RetiredAt = now;
        UpdatedAt = now;
        return true;
    }
}
