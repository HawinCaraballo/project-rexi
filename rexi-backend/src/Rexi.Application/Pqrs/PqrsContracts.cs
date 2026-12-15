using Rexi.Application.Common;
using Rexi.Domain.Pqrs;

namespace Rexi.Application.Pqrs;

public interface IPqrsRepository
{
    Task<IReadOnlyList<PqrsCase>> ListAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<PqrsCase>> ListByUnitsAsync(IReadOnlyCollection<Guid> unitIds, CancellationToken ct);

    /// <summary>Con su historial.</summary>
    Task<PqrsCase?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Sin cerrar, de todos los conjuntos (para el worker de plazos y cierres).</summary>
    Task<IReadOnlyList<PqrsCase>> OpenAsync(CancellationToken ct);

    /// <summary>El siguiente consecutivo del año en el conjunto (PQRS-2026-042).</summary>
    Task<int> NextSequenceAsync(Guid complexId, int year, CancellationToken ct);

    /// <summary>Números de las PQRS dadas, para mostrar a cuál está enlazada.</summary>
    Task<Dictionary<Guid, string>> NumbersAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);

    void Add(PqrsCase pqrs);
    void Add(PqrsEvent e);
    void Remove(PqrsEvent e);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Avisos de PQRS. *Dato pendiente*: app y correo; hoy solo quedan en el log.</summary>
public interface IPqrsNotifier
{
    /// <summary>A la administración: llegó una PQRS nueva o reabierta.</summary>
    Task ArrivedAsync(PqrsCase p, CancellationToken ct);

    /// <summary>Al residente: la administración respondió o dejó una nota.</summary>
    Task UpdatedAsync(PqrsCase p, PqrsEvent e, CancellationToken ct);

    /// <summary>A la administración: lleva 10 días hábiles sin respuesta (CU-1.08.06-05).</summary>
    Task DueSoonAsync(PqrsCase p, PqrsDeadline deadline, CancellationToken ct);
}

/// <summary>Fila de la bandeja (A6) y de «Mis PQRS» (C5). El plazo solo viene si está por responder.</summary>
public sealed record PqrsRowDto(
    Guid Id, string Number, string Unit, PqrsType Type, PqrsCategory Category, PqrsStatus Status, bool Reopened,
    DateTimeOffset CreatedAt, PqrsDeadline? Deadline, DateOnly? AutoCloseOn, string? Responsible);

public sealed record PqrsEventDto(DateTimeOffset At, PqrsEventKind Kind, string By, string? Text);

public sealed record PqrsDetailDto(
    Guid Id, string Number, string Unit, string Author, PqrsType Type, PqrsCategory Category, string Text, PqrsStatus Status, bool Reopened,
    string? LinkedTo, DateTimeOffset CreatedAt, PqrsDeadline? Deadline, DateOnly? AutoCloseOn, PqrsClosure? Closure, DateTimeOffset? ClosedAt,
    IReadOnlyList<PqrsEventDto> Events);

/// <summary>Lo que dice el aviso al radicar: «Radicada con el número … tiene hasta el … para responder».</summary>
public sealed record FiledPqrsDto(Guid Id, string Number, DateOnly Due);

public static class PqrsErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta PQRS no existe. Actualiza la lista.");
    public static readonly Error NotLiving = new(ErrorKind.Forbidden, "Solo quien vive en la unidad crea PQRS.");
    public static readonly Error NotPending = new(ErrorKind.Conflict, "Esta PQRS ya no está por responder. Actualiza la página.");
    public static readonly Error NotAnswered = new(ErrorKind.Conflict, "Esta PQRS ya no espera tu confirmación. Actualiza la página.");
    public static readonly Error AlreadyReopened = new(
        ErrorKind.Conflict, "Ya se reabrió una vez. Si sigue sin resolverse, crea una nueva PQRS y queda enlazada a esta.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Actualiza la página.");
}
