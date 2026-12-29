using Rexi.Application.Common;
using Rexi.Domain.Incidents;

namespace Rexi.Application.Incidents;

// Reporte de novedades (openspec/changes/reportes-novedades-ia; *Supuesto* hasta que el CEO apruebe el alcance).

public interface IIncidentRepository
{
    void Add(Incident incident);
    void Add(IncidentEvent e);

    /// <summary>Con su bitácora.</summary>
    Task<Incident?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Página del conjunto: primero lo más urgente y, a igual prioridad, lo más antiguo.</summary>
    Task<(IReadOnlyList<Incident> Rows, int Total)> ListAsync(Guid complexId, IncidentStatus? status, int page, int pageSize, CancellationToken ct);

    /// <summary>Las novedades de quien las reportó, con su bitácora.</summary>
    Task<IReadOnlyList<Incident>> ListOfUserAsync(Guid userId, CancellationToken ct);

    /// <summary>Cuántas ha reportado la persona desde ese momento; limita el uso de la IA.</summary>
    Task<int> CountOfUserSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct);

    /// <summary>La siguiente novedad con la clasificación de la IA pendiente, la que lleva más esperando; null si no hay.</summary>
    Task<Incident?> NextTriageRetryAsync(DateTimeOffset now, CancellationToken ct);

    Task<int> NextNumberAsync(Guid complexId, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Avisos de novedades por el centro de notificaciones.</summary>
public interface IIncidentNotifier
{
    /// <summary>A la administración: una novedad quedó «Urgente».</summary>
    Task UrgentAsync(Incident incident, CancellationToken ct);

    /// <summary>A quien la reportó: la administración la atendió, con la nota.</summary>
    Task AttendedAsync(Incident incident, string? note, CancellationToken ct);
}

public sealed record TriageResult(IncidentCategory Category, IncidentPriority Priority, string Explanation, PrioritySource Source);

/// <summary>
/// Sugiere categoría y prioridad sin salir del servidor. Solo ayuda: la persona manda. Implementaciones: reglas por palabras clave y «ninguna».
/// Si no puede, devuelve null y la novedad queda «Sin clasificar».
/// </summary>
public interface ITriageService
{
    Task<TriageResult?> ClassifyAsync(string text, string location, CancellationToken ct);
}

/// <summary>
/// Clasificación con un modelo de lenguaje externo. Recibe el texto ya sin datos personales y lanza una excepción si el servicio falla o
/// responde algo que no cumple el esquema.
/// </summary>
public interface IAiTriageService
{
    /// <summary>False si no está activada o le falta la llave.</summary>
    bool Available { get; }

    Task<TriageResult> ClassifyAsync(string text, string location, CancellationToken ct);
}

/// <summary>Límites de la clasificación con IA.</summary>
/// <param name="DailyLimit">Novedades por persona cada 24 horas que se consultan con la IA; las demás quedan con las reglas.</param>
/// <param name="Timeout">Tiempo máximo de cada consulta, para no bloquear el reporte.</param>
public sealed record TriageOptions(int DailyLimit, TimeSpan Timeout);

public sealed record IncidentRowDto(
    Guid Id, string Code, string Location, string Description, IncidentStatus Status, IncidentCategory Category, IncidentPriority Priority,
    PrioritySource PrioritySource, string? Explanation, string ReportedBy, ReporterKind ReportedFrom, bool HasPhoto, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record IncidentEventDto(DateTimeOffset At, IncidentEventKind Kind, string By, string? Detail);

/// <summary>Detalle de la administración: incluye la sugerencia original y quién cambió la prioridad.</summary>
public sealed record IncidentDetailDto(
    IncidentRowDto Incident, IncidentCategory? SuggestedCategory, IncidentPriority? SuggestedPriority, string? PriorityChangedBy, IReadOnlyList<IncidentEventDto> Events);

public sealed record IncidentPageDto(IReadOnlyList<IncidentRowDto> Items, int Total, int Page, int PageSize);

/// <summary>Lo que ve quien reportó: estado y la última nota de la administración, sin prioridad ni bitácora.</summary>
public sealed record MyIncidentDto(Guid Id, string Code, string Location, string Description, IncidentStatus Status, string? LastNote, DateTimeOffset CreatedAt);

public static class IncidentErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta novedad no existe. Actualiza la lista.");
    public static readonly Error PhotoMissing = new(ErrorKind.NotFound, "Esta novedad no tiene foto.");
    public static readonly Error NoComplex = new(ErrorKind.Forbidden, "Solo quienes están en un conjunto pueden reportar novedades.");

    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Actualiza la página.");

    public static Error Transition(IncidentStatus from, string target) =>
        new(ErrorKind.Conflict, $"No se puede pasar de «{Label(from)}» a «{target}».", $"Siguiente paso: {Incident.NextStep(from)}.");

    public static string Label(IncidentStatus s) => s switch
    {
        IncidentStatus.New => "Nueva",
        IncidentStatus.InReview => "En revisión",
        IncidentStatus.Attended => "Atendida",
        _ => "Descartada",
    };
}
