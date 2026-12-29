using Rexi.Application.Common;
using Rexi.Domain.Maintenance;

namespace Rexi.Application.Maintenance;

// Tickets de mantenimiento y preventivo (openspec/changes/tickets-mantenimiento; *Supuesto* hasta que el CEO apruebe el alcance).

public interface IMaintenanceRepository
{
    void Add(Ticket ticket);
    void Add(TicketEvent e);
    void Add(MaintenanceProvider provider);
    void Add(PreventiveTask task);

    /// <summary>Con su bitácora.</summary>
    Task<Ticket?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Página de tickets del conjunto, del más reciente al más antiguo; <c>area</c> filtra por la zona exacta (sin mayúsculas).</summary>
    Task<(IReadOnlyList<Ticket> Rows, int Total)> ListAsync(Guid complexId, TicketStatus? status, string? area, Guid? providerId, int page, int pageSize, CancellationToken ct);

    /// <summary>Los tickets de quien los pidió, con su bitácora.</summary>
    Task<IReadOnlyList<Ticket>> ListOfUserAsync(Guid userId, CancellationToken ct);

    /// <summary>Zonas con tickets y cuántos tiene cada una.</summary>
    Task<IReadOnlyList<AreaCount>> AreasAsync(Guid complexId, CancellationToken ct);

    /// <summary>El siguiente consecutivo del conjunto (MT-0001).</summary>
    Task<int> NextNumberAsync(Guid complexId, CancellationToken ct);

    Task<MaintenanceProvider?> GetProviderAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<MaintenanceProvider>> ProvidersAsync(Guid complexId, CancellationToken ct);

    Task<PreventiveTask?> GetTaskAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PreventiveTask>> TasksAsync(Guid complexId, CancellationToken ct);

    /// <summary>Tareas activas (no pausadas ni retiradas) de todos los conjuntos cuya fecha llegó.</summary>
    Task<IReadOnlyList<PreventiveTask>> DueTasksAsync(DateOnly today, CancellationToken ct);

    /// <summary>Tareas activas cuya fecha cae entre hoy y <c>until</c> y que aún no avisaron.</summary>
    Task<IReadOnlyList<PreventiveTask>> UpcomingTasksAsync(DateOnly today, DateOnly until, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record AreaCount(string Area, int Tickets);

/// <summary>Avisos de mantenimiento. *Dato pendiente*: app y correo (ver centro-notificaciones); hoy solo quedan en el log.</summary>
public interface IMaintenanceNotifier
{
    /// <summary>A la administración: llegó una solicitud nueva.</summary>
    Task CreatedAsync(Ticket ticket, CancellationToken ct);

    /// <summary>A quien la pidió: la administración la marcó resuelta.</summary>
    Task ResolvedAsync(Ticket ticket, CancellationToken ct);

    /// <summary>A la administración: faltan 7 días o menos para una tarea preventiva.</summary>
    Task UpcomingAsync(PreventiveTask task, CancellationToken ct);
}

public sealed record TicketRowDto(
    Guid Id, string Code, string Area, string Description, TicketStatus Status, string? Provider, string RequestedBy,
    bool Preventive, bool HasPhoto, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TicketEventDto(DateTimeOffset At, TicketEventKind Kind, string By, string? Detail);

public sealed record TicketDetailDto(TicketRowDto Ticket, int ReopenedCount, IReadOnlyList<TicketEventDto> Events);

public sealed record TicketPageDto(IReadOnlyList<TicketRowDto> Items, int Total, int Page, int PageSize);

/// <summary>Lo que ve quien pidió el mantenimiento: estado y la última nota de la administración, sin proveedor ni bitácora completa.</summary>
public sealed record MyTicketDto(
    Guid Id, string Code, string Area, string Description, TicketStatus Status, string? LastNote, bool HasPhoto,
    bool CanConfirm, bool CanReopen, DateTimeOffset CreatedAt);

public sealed record ProviderDto(Guid Id, string Name, string Specialty, string Contact, bool Active);

public sealed record PreventiveTaskDto(Guid Id, string Area, string Description, int Every, PeriodUnit Unit, DateOnly NextDate, string State);

public static class MaintenanceErrors
{
    public static readonly Error TicketNotFound = new(ErrorKind.NotFound, "Esta solicitud no existe. Actualiza la lista.");
    public static readonly Error ProviderNotFound = new(ErrorKind.NotFound, "Este proveedor no existe. Actualiza la lista.");
    public static readonly Error ProviderInactive = new(ErrorKind.Conflict, "Este proveedor está inactivo. Elige otro o actívalo.");
    public static readonly Error TaskNotFound = new(ErrorKind.NotFound, "Esta tarea no existe. Actualiza la lista.");
    public static readonly Error TaskClosed = new(ErrorKind.Conflict, "Esta tarea está retirada. Actualiza la lista.");
    public static readonly Error PhotoMissing = new(ErrorKind.NotFound, "Esta solicitud no tiene foto.");
    public static readonly Error NoComplex = new(ErrorKind.Forbidden, "Solo quienes están en un conjunto pueden pedir mantenimiento.");

    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Actualiza la página.");

    public static Error Transition(TicketStatus from, string target) =>
        new(ErrorKind.Conflict, $"No se puede pasar de «{Label(from)}» a «{target}».", $"Siguiente paso: {Ticket.NextStep(from)}.");

    public static string Label(TicketStatus s) => s switch
    {
        TicketStatus.New => "Nuevo",
        TicketStatus.Assigned => "Asignado",
        TicketStatus.InProgress => "En curso",
        TicketStatus.Resolved => "Resuelto",
        _ => "Cerrado",
    };
}
