namespace Rexi.Domain.Parcels;

public enum ParcelKind
{
    Package,
    Envelope,
    Document,
}

public enum ParcelDeliveryMethod
{
    /// <summary>Con el código de retiro de la unidad: puede recibir otra persona.</summary>
    Code,
    /// <summary>Comparando el documento de un residente de la unidad.</summary>
    Document,
}

/// <summary>
/// Una encomienda que llegó a portería (E07 › CU-1.07.01). Sin unidad queda en «Sin unidad» con el nombre de a quién va.
/// La mora no la afecta. Entregada = tiene una entrega vigente (no deshecha).
/// </summary>
public sealed class Parcel
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid? UnitId { get; set; }
    /// <summary>A quién va dirigida cuando no se sabe la unidad.</summary>
    public string? Recipient { get; init; }
    public ParcelKind Kind { get; init; }
    /// <summary>Empresa que la trae (opcional).</summary>
    public string? Sender { get; init; }
    /// <summary>Llave del archivo de la foto (opcional).</summary>
    public string? PhotoKey { get; init; }
    public DateTimeOffset ArrivedAt { get; init; }
    public Guid RegisteredBy { get; init; }
    /// <summary>CU-1.07.07: cuándo se envió el recordatorio de los 3 días.</summary>
    public DateTimeOffset? ReminderSentAt { get; set; }
    public Guid? DeliveryId { get; set; }
    public ParcelDelivery? Delivery { get; set; }
}

/// <summary>Entrega de todas las encomiendas pendientes de una unidad a la vez (CU-1.07.04 y .05).</summary>
public sealed class ParcelDelivery
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid UnitId { get; init; }
    /// <summary>Quién recibió: el nombre escrito (código) o el residente elegido (documento).</summary>
    public required string ReceivedBy { get; init; }
    public ParcelDeliveryMethod Method { get; init; }
    public Guid GuardUserId { get; init; }
    public DateTimeOffset At { get; init; }
    /// <summary>«Deshacer» en los segundos siguientes: las encomiendas vuelven a «Por entregar».</summary>
    public DateTimeOffset? UndoneAt { get; set; }
    /// <summary>El registro en la bitácora de portería.</summary>
    public Guid GateEventId { get; init; }
}

/// <summary>
/// Código de retiro de la unidad (CU-1.07.03): 4 dígitos, uno por unidad, sirve para todas sus pendientes.
/// Lo ve el residente; portería nunca lo recibe, solo lo escribe y el backend lo compara.
/// </summary>
public sealed class ParcelPickupCode
{
    public Guid UnitId { get; init; }
    public Guid ComplexId { get; init; }
    public required string Code { get; init; }
    /// <summary>Códigos equivocados seguidos. A los 3 se bloquea y solo se entrega con documento (*Supuesto* del prototipo, M12).</summary>
    public int FailedAttempts { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}
