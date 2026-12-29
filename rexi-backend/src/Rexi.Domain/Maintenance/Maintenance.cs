using Rexi.Domain.Common;

namespace Rexi.Domain.Maintenance;

// Tickets de mantenimiento y mantenimiento preventivo (openspec/changes/tickets-mantenimiento; *Supuesto* hasta que el CEO apruebe el alcance).

public enum TicketStatus
{
    New,
    Assigned,
    InProgress,
    Resolved,
    Closed,
}

public enum TicketEventKind
{
    Created,
    Assigned,
    Started,
    Resolved,
    Closed,
    Reopened,
    Note,
    /// <summary>La administración deshizo su último cambio de estado.</summary>
    Undone,
}

/// <summary>Un paso de la bitácora del ticket: quién y cuándo. No se edita.</summary>
public sealed class TicketEvent : BaseEntity
{
    public Guid TicketId { get; init; }
    public DateTimeOffset At { get; init; }
    public TicketEventKind Kind { get; init; }
    public required string By { get; init; }
    /// <summary>Nota de la administración, proveedor asignado o lo que se escribió al cambiar el estado.</summary>
    public string? Detail { get; init; }
}

/// <summary>Proveedor de mantenimiento del conjunto. No accede al sistema (*Supuesto*): solo la administración lo asigna.</summary>
public sealed class MaintenanceProvider : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public required string Name { get; set; }
    public required string Specialty { get; set; }
    /// <summary>Teléfono o correo de contacto de la empresa, no de una persona natural.</summary>
    public required string Contact { get; set; }
    /// <summary>Inactivo: no aparece para nuevas asignaciones pero conserva su historial.</summary>
    public bool Active { get; set; } = true;
}

/// <summary>
/// Solicitud de mantenimiento de una zona común. Estados: nuevo → asignado → en curso → resuelto → cerrado; el residente
/// puede reabrir una vez desde «resuelto». <c>xmin</c> (en la base) hace que dos cambios a la vez dejen uno solo (409).
/// </summary>
public sealed class Ticket : AuditableEntity
{
    public Guid ComplexId { get; init; }
    /// <summary>Consecutivo por conjunto (MT-0001).</summary>
    public int Number { get; init; }
    public string Code => $"MT-{Number:0000}";
    /// <summary>Zona común o activo en texto («Ascensor de la torre A»). *Supuesto:* sin registro formal de activos.</summary>
    public required string Area { get; init; }
    public required string Description { get; init; }
    public string? PhotoKey { get; init; }
    public TicketStatus Status { get; private set; } = TicketStatus.New;
    public Guid? ProviderId { get; private set; }
    public Guid? RequestedByUserId { get; init; }
    public required string RequestedByName { get; init; }
    public int ReopenedCount { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    /// <summary>Si nació de una tarea preventiva: la tarea y la fecha que la generó (únicas juntas).</summary>
    public Guid? PreventiveTaskId { get; init; }
    public DateOnly? DueDate { get; init; }
    public List<TicketEvent> Events { get; init; } = [];

    public TicketEvent Created(string by, DateTimeOffset now) => Log(TicketEventKind.Created, by, now, null);

    /// <summary>Asigna (o reasigna) a un proveedor desde «nuevo» o «asignado». Null si ya va más adelante.</summary>
    public TicketEvent? Assign(Guid providerId, string providerName, string? note, string by, DateTimeOffset now)
    {
        if (Status is not (TicketStatus.New or TicketStatus.Assigned)) return null;
        Status = TicketStatus.Assigned;
        ProviderId = providerId;
        return Log(TicketEventKind.Assigned, by, now, string.IsNullOrWhiteSpace(note) ? providerName : $"{providerName}. {note.Trim()}");
    }

    public TicketEvent? Start(string? note, string by, DateTimeOffset now) =>
        Status != TicketStatus.Assigned ? null : Move(TicketStatus.InProgress, TicketEventKind.Started, note, by, now);

    public TicketEvent? Resolve(string? note, string by, DateTimeOffset now)
    {
        if (Status != TicketStatus.InProgress) return null;
        ResolvedAt = now;
        return Move(TicketStatus.Resolved, TicketEventKind.Resolved, note, by, now);
    }

    /// <summary>Cierra desde «resuelto»: el residente confirma o la administración lo cierra.</summary>
    public TicketEvent? Close(string? note, string by, DateTimeOffset now) =>
        Status != TicketStatus.Resolved ? null : Move(TicketStatus.Closed, TicketEventKind.Closed, note, by, now);

    /// <summary>El residente reabre un ticket resuelto, una sola vez: vuelve a «asignado» con el mismo proveedor.</summary>
    public TicketEvent? Reopen(string by, DateTimeOffset now)
    {
        if (Status != TicketStatus.Resolved || ReopenedCount >= 1) return null;
        ReopenedCount++;
        ResolvedAt = null;
        return Move(TicketStatus.Assigned, TicketEventKind.Reopened, null, by, now);
    }

    /// <summary>
    /// Deshace el último cambio de estado y vuelve al anterior, según la bitácora. Cambiar de proveedor no se deshace aquí: se reasigna.
    /// </summary>
    public TicketEvent? Undo(string by, DateTimeOffset now)
    {
        var steps = new Stack<TicketStatus>([TicketStatus.New]);
        TicketEvent? last = null;
        foreach (var e in Events.OrderBy(e => e.At))
        {
            last = e;
            if (e.Kind == TicketEventKind.Undone) steps.Pop();
            else if (StatusOf(e.Kind) is { } s) steps.Push(s);
        }
        if (last is null || last.Kind == TicketEventKind.Reopened || StatusOf(last.Kind) is null || !UndoRules.Allows(last.By, last.At, by, now)) return null;
        steps.Pop();
        var previous = steps.Peek();
        if (last.Kind == TicketEventKind.Assigned)
        {
            if (previous != TicketStatus.New) return null;
            ProviderId = null;
        }
        if (last.Kind == TicketEventKind.Resolved) ResolvedAt = null;
        return Move(previous, TicketEventKind.Undone, null, by, now);
    }

    private static TicketStatus? StatusOf(TicketEventKind kind) => kind switch
    {
        TicketEventKind.Assigned or TicketEventKind.Reopened => TicketStatus.Assigned,
        TicketEventKind.Started => TicketStatus.InProgress,
        TicketEventKind.Resolved => TicketStatus.Resolved,
        TicketEventKind.Closed => TicketStatus.Closed,
        _ => null,
    };

    /// <summary>Nota de la administración en cualquier estado menos «cerrado».</summary>
    public TicketEvent? AddNote(string note, string by, DateTimeOffset now)
    {
        if (Status == TicketStatus.Closed || string.IsNullOrWhiteSpace(note)) return null;
        UpdatedAt = now;
        return Log(TicketEventKind.Note, by, now, note.Trim());
    }

    /// <summary>Qué sigue desde un estado: se muestra al rechazar una transición.</summary>
    public static string NextStep(TicketStatus from) => from switch
    {
        TicketStatus.New => "asigna la solicitud a un proveedor",
        TicketStatus.Assigned => "pásala a «En curso»",
        TicketStatus.InProgress => "márcala como «Resuelto»",
        TicketStatus.Resolved => "ciérrala o espera la confirmación del residente",
        _ => "esta solicitud ya está cerrada",
    };

    private TicketEvent Move(TicketStatus to, TicketEventKind kind, string? note, string by, DateTimeOffset now)
    {
        Status = to;
        UpdatedAt = now;
        return Log(kind, by, now, string.IsNullOrWhiteSpace(note) ? null : note.Trim());
    }

    private TicketEvent Log(TicketEventKind kind, string by, DateTimeOffset now, string? detail) => new() { TicketId = Id, At = now, Kind = kind, By = by, Detail = detail };
}

public enum PeriodUnit
{
    Days,
    Months,
    Years,
}

/// <summary>
/// Tarea preventiva periódica (por ejemplo «Revisión de bombas» cada 3 meses). Al llegar <see cref="NextDate"/> el trabajador
/// diario crea un ticket y calcula la siguiente fecha; pausada o retirada no crea tickets.
/// </summary>
public sealed class PreventiveTask : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public required string Area { get; set; }
    public required string Description { get; set; }
    public int Every { get; set; }
    public PeriodUnit Unit { get; set; }
    public DateOnly NextDate { get; set; }
    public bool Paused { get; private set; }
    public bool Retired { get; private set; }
    /// <summary>Fecha de la tarea para la que ya se avisó a la administración (7 días antes), para no repetir el aviso.</summary>
    public DateOnly? NoticeFor { get; set; }

    public bool Runs => !Paused && !Retired;

    public DateOnly Step(DateOnly from) => Unit switch
    {
        PeriodUnit.Days => from.AddDays(Every),
        PeriodUnit.Months => from.AddMonths(Every),
        _ => from.AddYears(Every),
    };

    /// <summary>Tras crear el ticket de hoy: la siguiente fecha, sin dejar fechas pasadas pendientes.</summary>
    public void Advance(DateOnly today)
    {
        do NextDate = Step(NextDate);
        while (NextDate <= today);
    }

    public bool Pause(DateTimeOffset now)
    {
        if (Paused || Retired) return false;
        Paused = true;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Reanuda sin crear tickets de lo que pasó mientras estuvo pausada: la fecha salta a la primera que no sea pasada.</summary>
    public bool Resume(DateOnly today, DateTimeOffset now)
    {
        if (!Paused || Retired) return false;
        Paused = false;
        while (NextDate < today) NextDate = Step(NextDate);
        UpdatedAt = now;
        return true;
    }

    public bool Retire(DateTimeOffset now)
    {
        if (Retired) return false;
        Retired = true;
        UpdatedAt = now;
        return true;
    }
}
