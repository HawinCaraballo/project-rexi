namespace Rexi.Domain.Rules;

public enum RuleKind
{
    Switch,
    Parameter,
}

public enum RuleRisk
{
    Low,
    High,
}

/// <summary>
/// Una regla del panel A8 (E09 › CU-1.09.01). Los textos (descripción, advertencia) viven en la interfaz; aquí van la
/// clave, el nombre para el historial, el riesgo y el valor de partida, que son los del prototipo (*Supuesto*).
/// </summary>
public sealed record RuleDefinition(
    string Id, RuleKind Kind, string Name, RuleRisk Risk, bool DefaultActive = false, int DefaultValue = 0,
    IReadOnlyList<int>? Options = null, bool NeedsAuthorization = false, Func<int, string>? Unit = null)
{
    public string Format(int value) => Unit?.Invoke(value) ?? value.ToString();
}

/// <summary>Catálogo de reglas, con los valores de partida de `conjunto.reglas` del prototipo.</summary>
public static class RuleCatalog
{
    public const string VibrateAtGate = "vibrar-porteria";
    public const string VisitorDocument = "documento-visitante";
    public const string VisitorParking = "cupo-visitantes";
    public const string VisitMaxHours = "duracion-visita";
    public const string BlockVisitors = "bloquear-visitantes";
    public const string ArrearsNoteAtGate = "nota-mora-porteria";
    public const string OverdueToBlock = "cuotas-para-bloquear";
    public const string BlockBookings = "bloquear-reservas";
    public const string VehicleAlert = "alerta-vehiculos";
    public const string NoticeDays = "aviso-previo";

    public static readonly IReadOnlyList<RuleDefinition> All =
    [
        new(VibrateAtGate, RuleKind.Switch, "Vibrar con el resultado en portería", RuleRisk.Low, DefaultActive: true),
        new(VisitorDocument, RuleKind.Switch, "Pedir documento al visitante", RuleRisk.Low),
        new(VisitorParking, RuleKind.Parameter, "Cupos de parqueadero para visitantes", RuleRisk.Low, DefaultValue: 6,
            Options: [0, 2, 4, 6, 8, 10, 12], Unit: n => n == 1 ? "1 cupo" : $"{n} cupos"),
        new(VisitMaxHours, RuleKind.Parameter, "Duración máxima de una visita", RuleRisk.Low, DefaultValue: 24,
            Options: [4, 8, 12, 24], Unit: n => $"{n} horas"),
        new(BlockVisitors, RuleKind.Switch, "Bloquear visitantes por mora", RuleRisk.High),
        new(ArrearsNoteAtGate, RuleKind.Switch, "Mostrar nota de mora en portería", RuleRisk.High, NeedsAuthorization: true),
        new(OverdueToBlock, RuleKind.Parameter, "Cuotas vencidas para bloquear", RuleRisk.Low, DefaultValue: 2,
            Options: [1, 2, 3, 4, 6], Unit: n => n == 1 ? "1 cuota" : $"{n} cuotas"),
        new(BlockBookings, RuleKind.Switch, "Bloquear reservas por mora", RuleRisk.Low, DefaultActive: true),
        new(VehicleAlert, RuleKind.Switch, "Avisar si una unidad tiene más vehículos que parqueaderos", RuleRisk.Low, DefaultActive: true),
        new(NoticeDays, RuleKind.Parameter, "Aviso antes de un bloqueo", RuleRisk.Low, DefaultValue: 5,
            Options: [3, 5, 8, 10], Unit: n => $"{n} días antes"),
    ];

    public static RuleDefinition? Find(string id) => All.FirstOrDefault(r => r.Id == id);

    /// <summary>Reglas de mora: aplican desde el umbral de cuotas vencidas y con aviso previo.</summary>
    public static readonly IReadOnlyList<string> Arrears = [BlockVisitors, BlockBookings, ArrearsNoteAtGate];
}

/// <summary>Valor guardado de una regla en un conjunto. Sin fila, la regla tiene su valor de partida.</summary>
public sealed class ComplexRuleSetting
{
    public Guid ComplexId { get; init; }
    public required string RuleId { get; init; }
    public bool Active { get; set; }
    public int Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Historial de reglas (CU-1.09.05): solo se agrega, no se edita ni se borra.</summary>
public sealed class RuleChange
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ComplexId { get; init; }
    public required string RuleId { get; init; }
    public required string RuleName { get; init; }
    public required string Change { get; init; }
    public Guid ByUserId { get; init; }
    public required string ByName { get; init; }
    public DateTimeOffset At { get; init; }
    /// <summary>Confirmó que el reglamento prevé la regla (riesgo alto).</summary>
    public bool ConfirmedBylaws { get; init; }
    /// <summary>Confirmó la autorización de los residentes (Ley 1581).</summary>
    public bool ConfirmedAuthorization { get; init; }
}

/// <summary>
/// Aviso de un bloqueo por mora (CU-1.09.06): la tarea diaria lo crea cuando una unidad llega al umbral con una regla de
/// mora activa, y el bloqueo aplica desde <c>AppliesFrom</c> (hoy + días de aviso). Se borra cuando la unidad sale del
/// umbral o la regla se apaga; si vuelve a caer en mora, se avisa otra vez.
/// </summary>
public sealed class ArrearsNotice
{
    public Guid ComplexId { get; init; }
    public Guid UnitId { get; init; }
    public required string RuleId { get; init; }
    public DateOnly NotifiedOn { get; init; }
    public DateOnly AppliesFrom { get; init; }
}
