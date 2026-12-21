using Rexi.Application.Common;
using Rexi.Domain.Bookings;

namespace Rexi.Application.Bookings;

public interface IBookingRepository
{
    Task<IReadOnlyList<BookingZone>> ZonesAsync(Guid complexId, CancellationToken ct);
    Task<BookingZone?> GetZoneAsync(Guid id, CancellationToken ct);
    void Add(BookingZone zone);

    /// <summary>Bloqueos vigentes (sin quitar) que tocan el rango; sin zona, los de todo el conjunto.</summary>
    Task<IReadOnlyList<ZoneClosure>> ClosuresAsync(Guid complexId, Guid? zoneId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<ZoneClosure?> GetClosureAsync(Guid id, CancellationToken ct);
    void Add(ZoneClosure closure);

    /// <summary>Reservas activas (confirmadas o pendientes) de la zona en el rango de días.</summary>
    Task<IReadOnlyList<Booking>> ActiveAsync(Guid zoneId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<IReadOnlyList<Booking>> OfUnitAsync(Guid unitId, CancellationToken ct);

    /// <summary>Pendientes del conjunto desde el día dado.</summary>
    Task<IReadOnlyList<Booking>> PendingAsync(Guid complexId, DateOnly from, CancellationToken ct);

    /// <summary>Reservas activas del conjunto en el rango; con zona, solo las de esa zona.</summary>
    Task<IReadOnlyList<Booking>> ActiveInComplexAsync(Guid complexId, Guid? zoneId, DateOnly from, DateOnly to, CancellationToken ct);

    /// <summary>Pendientes de todos los conjuntos que empiezan hasta el día dado (para la cancelación automática).</summary>
    Task<IReadOnlyList<Booking>> PendingUntilAsync(DateOnly to, CancellationToken ct);
    Task<Booking?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Reservas confirmadas con canon que ninguna cuota ha tomado, para que el cálculo filtre las ya realizadas (con seguimiento).</summary>
    Task<IReadOnlyList<Booking>> UnbilledWithFeeAsync(Guid complexId, CancellationToken ct);

    /// <summary>Reservas que cuentan en esas cuotas (con seguimiento, para soltarlas al anular el borrador).</summary>
    Task<IReadOnlyList<Booking>> OfFeesAsync(IEnumerable<Guid> feeIds, CancellationToken ct);

    /// <summary>Zona y fecha de cada reserva que cuenta en esas cuotas, para la línea «Zonas comunes».</summary>
    Task<IReadOnlyList<ZoneFeeLine>> FeeLinesAsync(IEnumerable<Guid> feeIds, CancellationToken ct);
    void Add(Booking booking);

    /// <summary>Dos reservas del mismo bloque: la segunda falla con <see cref="Common.Exceptions.ConflictException"/>.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Avisos de reservas. *Dato pendiente*: app y correo; hoy solo quedan en el log.</summary>
public interface IBookingNotifier
{
    /// <summary>A la administradora: una reserva espera su aprobación.</summary>
    Task RequestedAsync(Booking booking, string zone, CancellationToken ct);
    /// <summary>Al residente: su reserva se canceló por un bloqueo de fechas, con el motivo.</summary>
    Task CancelledByClosureAsync(Booking booking, string zone, string reason, CancellationToken ct);
    /// <summary>Al residente: la administración aprobó, rechazó o canceló su reserva, o se canceló sola; con el motivo.</summary>
    Task DecidedAsync(Booking booking, string zone, CancellationToken ct);
}

/// <summary>«Bloquear reservas por mora» y su umbral salen de las reglas del conjunto (E09, <c>RuleSet</c>).</summary>
public static class BookingDefaults
{
    /// <summary>Días que el residente ve en el calendario.</summary>
    public const int Days = 14;
}

public sealed record ZoneDayDto(int Day, int Opens, int Closes);

public sealed record ZoneDto(
    Guid Id, string Name, int Capacity, int BlockHours, int NoticeDays, int CancelHours, int MaxPerMonth, bool RequiresApproval,
    IReadOnlyList<ZoneDayDto> Schedule, decimal CanonAmount = 0);

/// <summary>Una reserva con canon que una cuota cobra; <see cref="ZoneFeeItemDto"/> es lo que ve el residente.</summary>
public sealed record ZoneFeeLine(Guid FeeId, string Zone, DateOnly Date, decimal Amount);

public sealed record ZoneFeeItemDto(string Zone, DateOnly Date, decimal Amount);

/// <summary>Zonas que ve el residente y si la mora le bloquea reservas nuevas (CU-1.07.09).</summary>
public sealed record MyBookingZonesDto(Guid UnitId, bool BlockedByArrears, bool ArrearsSuspended, IReadOnlyList<ZoneDto> Zones);

public enum BlockState
{
    Free,
    Taken,
    Unavailable,
}

public sealed record BlockDto(int Hour, int EndHour, BlockState State);

public enum BookingRuleKind
{
    MaxPerMonth,
    Notice,
}

/// <summary>La regla que incumple un día. El texto lo arma la pantalla, como en el prototipo.</summary>
public sealed record BookingRuleDto(BookingRuleKind Kind, int Used, int Max, int Month, int NoticeDays, DateOnly? From);

public sealed record DayAvailabilityDto(DateOnly Date, BookingRuleDto? Rule, IReadOnlyList<BlockDto> Blocks);

public sealed record ZoneAvailabilityDto(Guid ZoneId, IReadOnlyList<DayAvailabilityDto> Days);

public sealed record BookingDto(
    Guid Id, Guid ZoneId, string Zone, Guid UnitId, string Unit, string BookedBy, DateOnly Date, int Hour, int EndHour, int People,
    string? Note, BookingStatus Status, string? Reason, int CancelHours, bool CanCancel, DateTimeOffset CreatedAt, decimal Fee = 0);

public sealed record ClosureDto(Guid Id, Guid ZoneId, string Zone, DateOnly From, DateOnly To, string Reason);

/// <summary>A6 Zonas comunes: las zonas y las fechas bloqueadas de hoy en adelante.</summary>
public sealed record AdminZonesDto(IReadOnlyList<ZoneDto> Zones, IReadOnlyList<ClosureDto> Closures);

public sealed record ClosureResultDto(ClosureDto Closure, int Cancelled);

public static class BookingErrors
{
    public const string ArrearsCode = "reservas-bloqueadas-por-mora";
    public const string AffectedCode = "reservas-afectadas";

    public static readonly Error NoHome = new(ErrorKind.Forbidden, "Solo quien vive en la unidad reserva zonas comunes");
    public static readonly Error ZoneNotFound = new(ErrorKind.NotFound, "Esta zona ya no existe. Actualiza la página.");
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta reserva ya no existe. Actualiza la lista.");
    public static readonly Error ClosureNotFound = new(ErrorKind.NotFound, "Este bloqueo ya no existe. Actualiza la lista.");
    public static readonly Error NotActive = new(ErrorKind.Conflict, "Esta reserva ya no está activa. Actualiza la lista.");
    public static readonly Error CannotRestore = new(ErrorKind.Conflict, "Ya pasó el tiempo para deshacer.");
    public static readonly Error NotPending = new(ErrorKind.Conflict, "Esta reserva ya no está por aprobar. Actualiza la lista.");
    public static readonly Error Started = new(ErrorKind.Conflict, "Esta reserva ya empezó. Actualiza la lista.");

    public const string Taken = "Alguien reservó ese bloque justo antes que tú. Elige otro.";

    public static readonly Error Arrears = new(
        ErrorKind.Conflict,
        "Tu unidad tiene cuotas vencidas y el conjunto bloquea las reservas nuevas por mora. Al ponerte al día puedes reservar otra vez. Tus reservas ya confirmadas se mantienen.",
        Extensions: new Dictionary<string, object?> { ["code"] = ArrearsCode });

    public static Error TooLate(int hours) => new(ErrorKind.Conflict, $"Ya no se puede cancelar: el plazo era {hours} horas antes.");

    /// <summary>Hay reservas activas en esas fechas: la administradora confirma antes de cancelarlas.</summary>
    public static Error Affected(int n) => new(
        ErrorKind.Conflict,
        $"Hay {(n == 1 ? "1 reserva" : $"{n} reservas")} en esas fechas. Se cancelan y les avisamos a los residentes con el motivo.",
        Extensions: new Dictionary<string, object?> { ["code"] = AffectedCode, ["affected"] = n });
}
