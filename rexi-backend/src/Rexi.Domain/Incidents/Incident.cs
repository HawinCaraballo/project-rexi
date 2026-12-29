using Rexi.Domain.Common;

namespace Rexi.Domain.Incidents;

// Reporte de novedades del conjunto (openspec/changes/reportes-novedades-ia; *Supuesto* hasta que el CEO apruebe el alcance).
// Clasifican las reglas por palabras clave, la IA si está activada (Triage:Provider) o la administración, que siempre manda.

public enum IncidentStatus
{
    New,
    InReview,
    Attended,
    Discarded,
}

public enum IncidentCategory
{
    Unclassified,
    Maintenance,
    Security,
    Noise,
    Leak,
    Other,
}

public enum IncidentPriority
{
    Unclassified,
    Low,
    Medium,
    High,
    Urgent,
}

/// <summary>Quién fijó la prioridad actual: nadie todavía, las reglas por palabras clave, la IA o una persona.</summary>
public enum PrioritySource
{
    None,
    Rules,
    Ai,
    Person,
}

public enum ReporterKind
{
    Resident,
    Gate,
}

public enum IncidentEventKind
{
    Reported,
    PriorityChanged,
    InReview,
    Attended,
    Discarded,
    Note,
    /// <summary>La administración deshizo su último cambio de estado.</summary>
    Undone,
}

/// <summary>Un paso de la bitácora: quién y cuándo. No se edita.</summary>
public sealed class IncidentEvent : BaseEntity
{
    public Guid IncidentId { get; init; }
    public DateTimeOffset At { get; init; }
    public IncidentEventKind Kind { get; init; }
    public required string By { get; init; }
    public string? Detail { get; init; }
}

/// <summary>
/// Novedad reportada por un residente o por portería. Estados: nueva → en revisión → atendida o descartada (las dos últimas son finales);
/// desde «nueva» también se puede atender o descartar directo. <c>xmin</c> hace que dos cambios a la vez dejen uno solo (409).
/// </summary>
public sealed class Incident : AuditableEntity
{
    public Guid ComplexId { get; init; }
    /// <summary>Consecutivo por conjunto (NV-0001).</summary>
    public int Number { get; init; }
    public string Code => $"NV-{Number:0000}";
    /// <summary>Zona o unidad en texto («Parqueadero del sótano 1»).</summary>
    public required string Location { get; init; }
    public required string Description { get; init; }
    public string? PhotoKey { get; init; }
    public IncidentStatus Status { get; private set; } = IncidentStatus.New;
    public IncidentCategory Category { get; private set; }
    public IncidentPriority Priority { get; private set; }
    /// <summary>Para ordenar la bandeja: 0 urgente, 1 alta, 2 sin clasificar, 3 media, 4 baja.</summary>
    public int PriorityRank { get; private set; } = Rank(IncidentPriority.Unclassified);
    public PrioritySource PrioritySource { get; private set; }
    /// <summary>Lo que sugirió el triage la primera vez, para medir el acierto aunque una persona la cambie.</summary>
    public IncidentPriority? SuggestedPriority { get; private set; }
    public IncidentCategory? SuggestedCategory { get; private set; }
    public string? Explanation { get; private set; }
    public string? PriorityChangedBy { get; private set; }
    /// <summary>Veces que se le ha pedido a la IA sin que respondiera.</summary>
    public int TriageAttempts { get; private set; }
    /// <summary>Cuándo volver a pedirle la clasificación a la IA; null si no hay nada pendiente.</summary>
    public DateTimeOffset? TriageRetryAt { get; private set; }
    public Guid? ReportedByUserId { get; init; }
    public required string ReportedByName { get; init; }
    public ReporterKind ReportedFrom { get; init; }
    public List<IncidentEvent> Events { get; init; } = [];

    public static int Rank(IncidentPriority p) => p switch
    {
        IncidentPriority.Urgent => 0,
        IncidentPriority.High => 1,
        IncidentPriority.Unclassified => 2,
        IncidentPriority.Medium => 3,
        _ => 4,
    };

    public bool Final => Status is IncidentStatus.Attended or IncidentStatus.Discarded;

    public IncidentEvent Reported(string by, DateTimeOffset now) => Log(IncidentEventKind.Reported, by, now, null);

    /// <summary>Guarda lo que sugirió el triage. No se llama si no clasificó nada.</summary>
    public void ApplySuggestion(IncidentCategory category, IncidentPriority priority, string explanation, PrioritySource source)
    {
        Category = category;
        Priority = priority;
        PriorityRank = Rank(priority);
        PrioritySource = source;
        SuggestedCategory = category;
        SuggestedPriority = priority;
        Explanation = explanation;
    }

    /// <summary>Intentos con la IA antes de quedarse con la clasificación de respaldo (cerca de una hora en total).</summary>
    public const int MaxTriageAttempts = 6;

    /// <summary>
    /// Cuenta un intento y deja programado el siguiente, cada vez más espaciado (1, 2, 4… minutos). En los reintentos se llama antes de pedirle
    /// a la IA, para que otra instancia no tome la misma novedad.
    /// </summary>
    public void ScheduleTriageRetry(DateTimeOffset now)
    {
        TriageAttempts++;
        TriageRetryAt = TriageAttempts >= MaxTriageAttempts ? null : now.AddMinutes(1 << (TriageAttempts - 1));
    }

    /// <summary>Aplica lo que la IA respondió en un reintento. Devuelve false, sin cambiar nada, si una persona ya la clasificó o la cerró.</summary>
    public bool ApplyRetry(IncidentCategory category, IncidentPriority priority, string explanation, PrioritySource source)
    {
        TriageRetryAt = null;
        if (Final || PrioritySource == PrioritySource.Person) return false;
        ApplySuggestion(category, priority, explanation, source);
        return true;
    }

    /// <summary>La administración corrige la prioridad (y la categoría si la manda). Guarda quién; la sugerencia original queda aparte.</summary>
    public IncidentEvent? ChangePriority(IncidentPriority priority, IncidentCategory? category, string by, DateTimeOffset now)
    {
        if (Final || priority == IncidentPriority.Unclassified) return null;
        var from = Priority;
        Priority = priority;
        PriorityRank = Rank(priority);
        PrioritySource = PrioritySource.Person;
        PriorityChangedBy = by;
        TriageRetryAt = null;
        if (category is { } c && c != IncidentCategory.Unclassified) Category = c;
        UpdatedAt = now;
        return Log(IncidentEventKind.PriorityChanged, by, now, $"De «{Label(from)}» a «{Label(priority)}»");
    }

    public IncidentEvent? Review(string? note, string by, DateTimeOffset now) =>
        Status != IncidentStatus.New ? null : Move(IncidentStatus.InReview, IncidentEventKind.InReview, note, by, now);

    public IncidentEvent? Attend(string? note, string by, DateTimeOffset now) =>
        Final ? null : Move(IncidentStatus.Attended, IncidentEventKind.Attended, note, by, now);

    public IncidentEvent? Discard(string? note, string by, DateTimeOffset now) =>
        Final ? null : Move(IncidentStatus.Discarded, IncidentEventKind.Discarded, note, by, now);

    /// <summary>Deshace el último cambio de estado y vuelve al anterior, según la bitácora.</summary>
    public IncidentEvent? Undo(string by, DateTimeOffset now)
    {
        var steps = new Stack<IncidentStatus>([IncidentStatus.New]);
        IncidentEvent? last = null;
        foreach (var e in Events.OrderBy(e => e.At))
        {
            last = e;
            if (e.Kind == IncidentEventKind.Undone) steps.Pop();
            else if (StatusOf(e.Kind) is { } s) steps.Push(s);
        }
        if (last is null || StatusOf(last.Kind) is null || !UndoRules.Allows(last.By, last.At, by, now)) return null;
        steps.Pop();
        return Move(steps.Peek(), IncidentEventKind.Undone, null, by, now);
    }

    private static IncidentStatus? StatusOf(IncidentEventKind kind) => kind switch
    {
        IncidentEventKind.InReview => IncidentStatus.InReview,
        IncidentEventKind.Attended => IncidentStatus.Attended,
        IncidentEventKind.Discarded => IncidentStatus.Discarded,
        _ => null,
    };

    public IncidentEvent? AddNote(string note, string by, DateTimeOffset now)
    {
        if (Final || string.IsNullOrWhiteSpace(note)) return null;
        UpdatedAt = now;
        return Log(IncidentEventKind.Note, by, now, note.Trim());
    }

    public static string Label(IncidentPriority p) => p switch
    {
        IncidentPriority.Low => "Baja",
        IncidentPriority.Medium => "Media",
        IncidentPriority.High => "Alta",
        IncidentPriority.Urgent => "Urgente",
        _ => "Sin clasificar",
    };

    public static string NextStep(IncidentStatus from) => from switch
    {
        IncidentStatus.New => "ponla «En revisión», atiéndela o descártala",
        IncidentStatus.InReview => "atiéndela o descártala",
        _ => "esta novedad ya está cerrada",
    };

    private IncidentEvent Move(IncidentStatus to, IncidentEventKind kind, string? note, string by, DateTimeOffset now)
    {
        Status = to;
        UpdatedAt = now;
        if (Final) TriageRetryAt = null;
        return Log(kind, by, now, string.IsNullOrWhiteSpace(note) ? null : note.Trim());
    }

    private IncidentEvent Log(IncidentEventKind kind, string by, DateTimeOffset now, string? detail) => new() { IncidentId = Id, At = now, Kind = kind, By = by, Detail = detail };
}
