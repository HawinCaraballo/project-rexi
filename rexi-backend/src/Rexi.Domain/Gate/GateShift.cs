namespace Rexi.Domain.Gate;

/// <summary>Cómo terminó un turno (F9b).</summary>
public enum ShiftClosure
{
    /// <summary>Lo cerró el vigilante.</summary>
    Guard,
    /// <summary>Otro vigilante empezó el suyo en el mismo equipo.</summary>
    UserChange,
    /// <summary>La administración restableció su PIN o su contraseña.</summary>
    AccessReset,
    Deactivated,
    /// <summary>Nadie lo cerró y pasó el máximo de horas.</summary>
    Expired,
}

/// <summary>Turno de portería (E09 › CU-1.09.10): quién recibió la caseta y cuándo. No se edita ni se borra.</summary>
public sealed class GateShift
{
    /// <summary>*Supuesto*: ningún turno dura más de 24 horas. Uno olvidado se da por cerrado ahí.</summary>
    public static readonly TimeSpan MaxLength = TimeSpan.FromHours(24);

    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid GuardUserId { get; init; }
    /// <summary>Equipo de la caseta (un id al azar que guarda el navegador). Dos vigilantes a la vez usan equipos distintos.</summary>
    public required string DeviceId { get; init; }
    public DateTimeOffset OpenedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public ShiftClosure? Closure { get; private set; }

    public DateTimeOffset Limit => OpenedAt + MaxLength;

    public bool IsOpenAt(DateTimeOffset now) => ClosedAt is null && now < Limit;

    /// <summary>Lo cierra. Si ya había pasado el máximo, queda cerrado en ese límite y no ahora.</summary>
    public void Close(ShiftClosure closure, DateTimeOffset now)
    {
        if (ClosedAt is not null) return;
        (ClosedAt, Closure) = now < Limit ? (now, closure) : (Limit, ShiftClosure.Expired);
    }
}
