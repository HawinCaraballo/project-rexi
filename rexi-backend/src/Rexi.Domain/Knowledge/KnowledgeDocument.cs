using Rexi.Domain.Common;

namespace Rexi.Domain.Knowledge;

// Biblioteca de documentos del conjunto (openspec/changes/chatbot-reglamento; *Supuesto* hasta que el CEO apruebe el alcance).
// El bot (Assistant.cs) responde solo con los fragmentos de las versiones vigentes.

public enum DocumentKind
{
    Regulation,
    Manual,
    Minutes,
    Other,
}

/// <summary>Preparación del documento para el bot: pendiente, lista para consultar, o sin texto que leer (PDF escaneado).</summary>
public enum IndexStatus
{
    Pending,
    Ready,
    Unreadable,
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

    public IndexStatus Index { get; set; } = IndexStatus.Pending;
    public DateTimeOffset? IndexedAt { get; set; }
    /// <summary>Modelo de embeddings con el que se indexó: los vectores de dos modelos no se comparan, y al cambiarlo se vuelve a indexar.</summary>
    public string? IndexedWith { get; set; }
    public int IndexAttempts { get; set; }
    /// <summary>No se intenta antes de esta hora: aparta la versión mientras se indexa y espacia los reintentos si la IA falla.</summary>
    public DateTimeOffset? NextIndexAt { get; set; }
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

    /// <summary>Deshace el retiro recién hecho. El documento no guarda quién lo retiró, así que solo se mira el tiempo.</summary>
    public bool UndoRetire(DateTimeOffset now)
    {
        if (!Retired || RetiredAt is not { } at || now - at > UndoRules.Window) return false;
        Retired = false;
        RetiredAt = null;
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
