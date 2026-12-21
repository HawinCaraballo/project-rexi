namespace Rexi.Domain.Bookings;

/// <summary>
/// Zona común que se reserva (E07 › CU-1.07.13). Sin cobro en el MVP 1. Los cambios aplican a reservas nuevas:
/// cada reserva guarda su bloque y su plazo para cancelar.
/// </summary>
public sealed class BookingZone
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public required string Name { get; set; }
    public int Capacity { get; set; }
    /// <summary>Horas por bloque: cada reserva dura un bloque.</summary>
    public int BlockHours { get; set; }
    /// <summary>Días de antelación mínima; 0 es «El mismo día».</summary>
    public int NoticeDays { get; set; }
    /// <summary>Horas antes del inicio hasta las que se puede cancelar.</summary>
    public int CancelHours { get; set; }
    public int MaxPerMonth { get; set; }
    public bool RequiresApproval { get; set; }
    /// <summary>Canon por reserva en pesos (*Supuesto*); 0 es sin canon. Cada reserva copia el vigente al crearse.</summary>
    public decimal CanonAmount { get; set; }
    /// <summary>Solo los días que abre, con su hora de apertura y cierre.</summary>
    public List<ZoneDay> Schedule { get; set; } = [];
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Un día que la zona abre. <c>Day</c> es el de <see cref="DayOfWeek"/> (0 = domingo); las horas son de Colombia.</summary>
public sealed class ZoneDay
{
    public int Day { get; set; }
    public int Opens { get; set; }
    public int Closes { get; set; }
}

/// <summary>Fechas bloqueadas por mantenimiento o un evento del conjunto (CU-1.07.14). Quitar el bloqueo lo marca, no lo borra.</summary>
public sealed class ZoneClosure
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid ZoneId { get; init; }
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public required string Reason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RemovedAt { get; set; }
}

public enum BookingStatus
{
    Confirmed,
    Pending,
    Rejected,
    Cancelled,
}

/// <summary>Reserva de una zona a nombre de la unidad (el arrendatario también reserva). Activa: confirmada o pendiente.</summary>
public sealed class Booking
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid ZoneId { get; init; }
    public Guid UnitId { get; init; }
    public Guid BookedByUserId { get; init; }
    public required string BookedByName { get; init; }
    /// <summary>Día y hora de inicio, de Colombia.</summary>
    public DateOnly Date { get; init; }
    public int Hour { get; init; }
    /// <summary>Hora de fin, con el bloque de la zona cuando se reservó.</summary>
    public int EndHour { get; init; }
    public int People { get; init; }
    public string? Note { get; init; }
    /// <summary>Plazo para cancelar de la zona cuando se reservó.</summary>
    public int CancelHours { get; init; }
    /// <summary>Canon de la zona cuando se reservó; no cambia si la zona cambia de canon.</summary>
    public decimal FeeAmount { get; init; }

    /// <summary>Cuota que cobra el canon; null mientras no entra a ninguna (anular el borrador la suelta).</summary>
    public Guid? FeeId { get; set; }

    /// <summary>Cuándo se envió la cuota que lo incluye.</summary>
    public DateTimeOffset? ChargedAt { get; set; }
    public BookingStatus Status { get; set; }
    /// <summary>Lo que ve el residente en «Qué sigue» cuando se rechaza o se cancela.</summary>
    public string? Reason { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>Estado antes de la última decisión de la administración (aprobar, rechazar o cancelar), para «Deshacer».</summary>
    public BookingStatus? PreviousStatus { get; set; }

    /// <summary>Cuándo decidió la administración; «Deshacer» vale 15 s desde aquí.</summary>
    public DateTimeOffset? DecidedAt { get; set; }

    public bool Active => Status is BookingStatus.Confirmed or BookingStatus.Pending;
}
