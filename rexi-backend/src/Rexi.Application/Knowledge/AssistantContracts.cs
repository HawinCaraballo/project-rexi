using Rexi.Application.Common;
using Rexi.Domain.Knowledge;

namespace Rexi.Application.Knowledge;

// Bot del reglamento (openspec/changes/chatbot-reglamento). El proveedor de IA queda detrás de estas interfaces.

/// <summary>Límites del bot. Los valores por defecto son *Supuesto*: se ajustan por configuración (<c>Assistant:*</c>).</summary>
public sealed record AssistantOptions(int DailyLimit, double MinSimilarity)
{
    /// <summary>Fragmentos que recibe el modelo en cada pregunta.</summary>
    public const int Fragments = 5;
    public const int MaxQuestion = 500;
}

/// <summary>La IA no respondió, respondió mal o no está configurada. El mensaje es para el registro, nunca para el residente.</summary>
public sealed class AssistantUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public interface IEmbeddingService
{
    /// <summary>False si no hay llave configurada: no se indexa ni se responde.</summary>
    bool Available { get; }
    string Model { get; }
    /// <summary>Un vector por texto, en el mismo orden.</summary>
    Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(string title, IReadOnlyList<string> texts, CancellationToken ct);
    Task<float[]> EmbedQuestionAsync(string question, CancellationToken ct);
}

public enum AnswerKind
{
    Answered,
    NotFound,
    PersonalData,
}

/// <summary>Lo que dijo el modelo. <paramref name="Sources"/>: posiciones (desde 0) de los fragmentos que usó.</summary>
public sealed record ModelAnswer(AnswerKind Kind, string Text, IReadOnlyList<int> Sources, int InputTokens, int OutputTokens);

public interface IAnswerService
{
    Task<ModelAnswer> AnswerAsync(string question, IReadOnlyList<FoundChunk> fragments, CancellationToken ct);
}

/// <summary>Lee el texto de un PDF, una entrada por página. Null si el archivo no se puede leer.</summary>
public interface IPdfTextReader
{
    IReadOnlyList<string>? ReadPages(Stream pdf);
}

/// <summary>Versión apartada para indexar.</summary>
public sealed record VersionToIndex(Guid VersionId, Guid DocumentId, Guid ComplexId, string Title, string Label, string FileKey, int Attempts);

/// <summary>Fragmento encontrado. <paramref name="Similarity"/>: 1 es idéntico, 0 no tiene relación.</summary>
public sealed record FoundChunk(Guid DocumentId, string Title, string Version, string? Section, int Page, string Text, double Similarity);

public interface IAssistantRepository
{
    /// <summary>Aparta la siguiente versión vigente sin indexar (o indexada con otro modelo) para que nadie más la tome. Null si no hay.</summary>
    Task<VersionToIndex?> ClaimNextAsync(string model, DateTimeOffset now, CancellationToken ct);
    /// <summary>Reemplaza los fragmentos del documento por los de esta versión y la deja lista, en una sola transacción.</summary>
    Task SaveIndexAsync(VersionToIndex version, IReadOnlyList<DocumentChunk> chunks, IReadOnlyList<float[]> vectors, string model, DateTimeOffset now, CancellationToken ct);
    Task MarkUnreadableAsync(Guid versionId, DateTimeOffset now, CancellationToken ct);
    Task PostponeAsync(Guid versionId, DateTimeOffset until, CancellationToken ct);

    /// <summary>Los fragmentos más parecidos, solo de versiones vigentes y no retiradas de ese conjunto, del más parecido al menos.</summary>
    Task<IReadOnlyList<FoundChunk>> SearchAsync(Guid complexId, float[] question, string model, int take, CancellationToken ct);

    Task<int> UsedTodayAsync(Guid userId, DateOnly day, CancellationToken ct);
    /// <summary>Descuenta una pregunta sin pasar del límite, aunque lleguen varias a la vez. False si ya no quedan.</summary>
    Task<bool> TakeQuestionAsync(Guid userId, DateOnly day, int limit, CancellationToken ct);
    /// <summary>Devuelve la pregunta cuando la IA falló.</summary>
    Task ReturnQuestionAsync(Guid userId, DateOnly day, CancellationToken ct);
    Task AddTokensAsync(Guid userId, DateOnly day, int input, int output, CancellationToken ct);

    Task AddUnansweredAsync(UnansweredQuestion question, CancellationToken ct);
    Task<IReadOnlyList<UnansweredQuestion>> ListUnansweredAsync(Guid complexId, int take, CancellationToken ct);
}

public sealed record AssistantComplexDto(Guid Id, string Name);

/// <summary><paramref name="ResetsAt"/>: cuándo vuelve a tener todas sus preguntas (medianoche en Colombia).</summary>
public sealed record AssistantStatusDto(bool Available, int DailyLimit, int Remaining, DateTimeOffset ResetsAt, IReadOnlyList<AssistantComplexDto> Complexes);

public sealed record CitationDto(Guid DocumentId, string Title, string Version, string? Section, int Page);

/// <summary><paramref name="Answer"/> solo viene cuando hay respuesta; los demás textos los pone la interfaz según <paramref name="Kind"/>.</summary>
public sealed record AssistantReplyDto(AnswerKind Kind, string? Answer, IReadOnlyList<CitationDto> Citations, int Remaining);

public sealed record UnansweredQuestionDto(Guid Id, string Text, DateOnly AskedOn);

public sealed record UnansweredQuestionsDto(bool AssistantAvailable, IReadOnlyList<UnansweredQuestionDto> Questions);

public static class AssistantErrors
{
    public static readonly Error Unavailable = new(ErrorKind.Unavailable, "Por ahora no puedo responder", "Puedes consultar los documentos del conjunto en la biblioteca.");
    public static readonly Error NoComplex = new(ErrorKind.NotFound, "Este conjunto no existe o no es el tuyo.");

    public static Error DailyLimit(int limit, DateTimeOffset resetsAt) =>
        new(ErrorKind.TooManyRequests, "Llegaste al límite de preguntas de hoy", $"Puedes hacer {limit} preguntas por día. Mañana vuelves a tenerlas todas.",
            new Dictionary<string, object?> { ["resetsAt"] = resetsAt });
}
