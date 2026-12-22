using Rexi.Domain.Common;

namespace Rexi.Domain.Knowledge;

// Bot del reglamento (openspec/changes/chatbot-reglamento).

/// <summary>Un trozo del documento con su página y su sección, para citar de dónde sale la respuesta. Su vector vive solo en la base.</summary>
public sealed class DocumentChunk : BaseEntity
{
    public Guid ComplexId { get; init; }
    public Guid DocumentId { get; init; }
    public Guid VersionId { get; init; }
    public int Position { get; init; }
    public int Page { get; init; }
    /// <summary>«art. 12», «cap. IV». Null si el texto no tiene títulos reconocibles: se cita la página.</summary>
    public string? Section { get; init; }
    public required string Text { get; init; }
}

/// <summary>
/// Pregunta que los documentos no responden. A propósito no guarda quién la hizo ni la hora exacta, solo el día:
/// la administración completa los documentos sin saber quién preguntó.
/// </summary>
public sealed class UnansweredQuestion : BaseEntity
{
    public Guid ComplexId { get; init; }
    public required string Text { get; init; }
    public DateOnly AskedOn { get; init; }
}

/// <summary>Uso del bot por persona y día: para el límite diario y para saber cuánto se gasta. No guarda qué preguntó.</summary>
public sealed class AssistantUsage
{
    public Guid UserId { get; init; }
    public DateOnly Day { get; init; }
    public int Questions { get; init; }
    public int InputTokens { get; init; }
    public int OutputTokens { get; init; }
}
