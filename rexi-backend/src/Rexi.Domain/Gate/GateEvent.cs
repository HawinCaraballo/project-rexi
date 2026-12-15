namespace Rexi.Domain.Gate;

/// <summary>Qué pasó en portería (B4 Bitácora): los tipos de `textoEvento` del prototipo.</summary>
public enum GateEventKind
{
    /// <summary>Entrada de una visita.</summary>
    Entry,
    Exit,
    Denied,
    /// <summary>Entrada de un residente o de su vehículo.</summary>
    Resident,
    Correction,
    Emergency,
    /// <summary>Entrega de encomiendas (E07 › CU-1.07.04 y .05).</summary>
    Parcel,
}

/// <summary>
/// Un registro de la bitácora de portería (E05, E00 CU-1.00.05). No se edita ni se borra: un error se corrige con un
/// registro nuevo. La única excepción es «Deshacer» en los segundos siguientes (CU-1.00.06), que lo marca como deshecho.
/// </summary>
public sealed class GateEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public Guid? UnitId { get; init; }
    public GateEventKind Kind { get; init; }
    /// <summary>«Camila Ortiz | QR», «RTX482» o «Luis Vargas | Llamada», como en el prototipo.</summary>
    public required string Who { get; init; }
    /// <summary>«A-101»: se guarda el texto para que la bitácora no cambie si la estructura cambia.</summary>
    public required string UnitLabel { get; init; }
    public string? Note { get; init; }
    public Guid? VisitId { get; init; }
    public Guid? VehicleId { get; init; }
    public Guid GuardUserId { get; init; }
    public DateTimeOffset At { get; init; }
    public DateTimeOffset? UndoneAt { get; set; }
    /// <summary>Anulado por una corrección (CU-1.05.10): sigue en la bitácora, pero ya no cuenta para saber quién está adentro.</summary>
    public Guid? VoidedBy { get; set; }
    /// <summary>Corrección: el registro que corrige.</summary>
    public Guid? CorrectsId { get; init; }
}
