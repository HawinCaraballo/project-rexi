using Rexi.Application.Common;
using Rexi.Domain.Gate;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Gate;

/// <summary>Unidad del conjunto como la ve portería: «A-101» y su parqueadero (la misma fuente que la administradora).</summary>
public sealed record GateUnitRow(Guid Id, string Label, IReadOnlyList<string> ParkingSlots);

/// <summary>Un residente o alguien de su núcleo familiar, para buscar por documento (CU-1.05.03).</summary>
public sealed record GatePersonRow(Guid Id, Guid UnitId, string Name, string Role, string Document);

public sealed record GateResidentRow(string Name, Rexi.Domain.Residential.ResidentRelation Relation, string? Phone);

public interface IGateRepository
{
    Task<IReadOnlyList<GateUnitRow>> UnitsAsync(Guid complexId, CancellationToken ct);
    /// <summary>Vehículos con esa placa o con esa placa autorizada (cambio de un aprobado aún en revisión).</summary>
    Task<IReadOnlyList<Vehicle>> VehiclesByPlateAsync(Guid complexId, string plate, CancellationToken ct);
    Task<Vehicle?> GetVehicleAsync(Guid id, CancellationToken ct);
    /// <summary>Vehículos aprobados de la unidad: una visita con esa placa no ocupa un cupo de visitantes.</summary>
    Task<bool> IsUnitVehicleAsync(Guid unitId, string plate, CancellationToken ct);
    Task<IReadOnlyList<Visit>> VisitsByPlateAsync(Guid complexId, string plate, CancellationToken ct);
    /// <summary>Por código corto o valor del QR, en cualquier conjunto: un QR de otro conjunto se distingue.</summary>
    Task<Visit?> VisitByCodeAsync(string code, CancellationToken ct);
    Task<Visit?> GetVisitAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Visit>> VisitsOfUnitAsync(Guid unitId, CancellationToken ct);
    Task<IReadOnlyList<string>> KnownPlatesAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<GateResidentRow>> ResidentsOfUnitAsync(Guid unitId, CancellationToken ct);
    Task<Guid?> FirstResidentAsync(Guid unitId, CancellationToken ct);
    /// <summary>Residentes no retirados y núcleo familiar vigente del conjunto (o de una unidad).</summary>
    Task<IReadOnlyList<GatePersonRow>> PeopleAsync(Guid complexId, Guid? unitId, CancellationToken ct);
    Task<bool> ShortCodeExistsAsync(string code, CancellationToken ct);
    /// <summary>Visitas adentro y cupos de visitantes ocupados.</summary>
    Task<(int Inside, int Parked)> CountInsideAsync(Guid complexId, CancellationToken ct);
    /// <summary>Último registro vigente (no deshecho) de entrada o salida del vehículo.</summary>
    Task<GateEventKind?> LastVehicleMoveAsync(Guid vehicleId, CancellationToken ct);
    Task<IReadOnlyList<GateEvent>> VisitMovesAsync(Guid visitId, CancellationToken ct);
    Task<GateEvent?> GetEventAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<GateEvent>> EventsAsync(Guid complexId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
    Task<IReadOnlyList<Visit>> VisitsInsideAsync(Guid complexId, CancellationToken ct);
    /// <summary>Novedades urgentes sin atender ni descartar, lo más antiguo primero.</summary>
    Task<IReadOnlyList<GateIncidentRow>> UrgentIncidentsAsync(Guid complexId, int max, CancellationToken ct);
    /// <summary>Visitas puntuales vigentes o que empiezan antes de `until`, que aún no entran.</summary>
    Task<IReadOnlyList<Visit>> ArrivingVisitsAsync(Guid complexId, DateTimeOffset now, DateTimeOffset until, int max, CancellationToken ct);
    /// <summary>Reglas del conjunto (E09): cupos de visitantes y reglas de mora.</summary>
    Task<Rexi.Application.Rules.RuleSet> RulesAsync(Guid complexId, CancellationToken ct);
    Task<Rexi.Application.Rules.UnitArrears> ArrearsAsync(Guid complexId, Guid unitId, DateOnly today, Rexi.Application.Rules.RuleSet rules, CancellationToken ct);
    /// <summary>Placas que entran hoy: aprobadas o con una placa autorizada mientras se revisa el cambio. `Inside`: su último registro es una entrada.</summary>
    Task<IReadOnlyList<OfflineVehicleRow>> AuthorizedVehiclesAsync(Guid complexId, CancellationToken ct);
    /// <summary>Visitas adentro o que podrían entrar antes de `until`. Las frecuentes, sin mirar su franja.</summary>
    Task<IReadOnlyList<Visit>> CurrentVisitsAsync(Guid complexId, DateTimeOffset now, DateTimeOffset until, CancellationToken ct);
    /// <summary>El registro que un equipo ya había enviado con ese id.</summary>
    Task<GateEvent?> EventByLocalIdAsync(Guid complexId, Guid localId, CancellationToken ct);
    /// <summary>La persona es del conjunto (portería o administración).</summary>
    Task<bool> BelongsToComplexAsync(Guid userId, Guid complexId, CancellationToken ct);
    /// <summary>Lo que chocó al sincronizar y la administración no ha revisado, lo más antiguo primero.</summary>
    Task<IReadOnlyList<GateEvent>> PendingReviewsAsync(Guid complexId, CancellationToken ct);
    /// <summary>Guarda; si el mismo registro del equipo ya llegó por otro lado, no guarda nada y devuelve false.</summary>
    Task<bool> TrySaveNewAsync(CancellationToken ct);
    void Add(GateEvent e);
    void Add(Visit v);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Franja grande del resultado (`GuardResult`).</summary>
public enum GateOutcome
{
    Authorized,
    OnFoot,
    Denied,
}

public enum GateMatchType
{
    Vehicle,
    Visit,
    /// <summary>Residente o núcleo familiar encontrado por su documento (CU-1.05.03).</summary>
    Resident,
}

/// <summary>
/// Un resultado de la búsqueda, ya decidido por el backend (CU-1.05.01): qué franja, el detalle, la nota y qué botones.
/// `CanEnter`: registrar entrada o salida (según `Inside`). Si no, `CanCall` ofrece «Llamar a la unidad»;
/// `ClaimsResident` añade «Dice ser residente»; sin ninguno, «Negar entrada».
/// </summary>
public sealed record GateMatchDto(
    GateMatchType Type, Guid Id, Guid? UnitId, string Unit, string Name, string Label,
    GateOutcome Outcome, string Detail, string? Note, bool Inside, bool CanEnter, bool CanCall, bool ClaimsResident, bool Emergency = false);

public enum GateSearchKind
{
    /// <summary>Un solo resultado.</summary>
    Match,
    /// <summary>Varias coincidencias: el vigilante elige.</summary>
    Many,
    /// <summary>Se escribió una unidad: va a «Llamar a la unidad».</summary>
    Unit,
    None,
}

public sealed record GateSearchDto(GateSearchKind Kind, string Query, IReadOnlyList<GateMatchDto> Matches, Guid? UnitId, IReadOnlyList<string> Suggestions);

/// <summary>«Verificar residente»: el resultado si el documento está en la unidad; si no, se llama a la unidad.</summary>
public sealed record GateVerifyDto(bool Found, GateMatchDto? Match);

public sealed record GateUnitOptionDto(Guid Id, string Label);

public sealed record GateExpectedDto(Guid Id, string Name, string Window);

public sealed record GateResidentDto(string Name, string Role, string? Phone);

/// <summary><c>VisitorsBlocked</c>: «Bloquear visitantes por mora» aplica a la unidad; portería no registra la llamada, solo urgencias.</summary>
public sealed record GateUnitDto(Guid Id, string Label, IReadOnlyList<GateResidentDto> Residents, IReadOnlyList<GateExpectedDto> Expected, bool VisitorsBlocked);

/// <summary>`ParcelsPending`: encomiendas por entregar con y sin unidad (E07).</summary>
public sealed record GateSummaryDto(int VisitorsInside, int ParkingUsed, int ParkingTotal, int ParcelsPending);

/// <summary>
/// `Voided`: una corrección lo anuló (se sigue viendo en la bitácora, no se puede volver a corregir).
/// `Offline`: se registró sin conexión. `Review`: por qué chocó al sincronizar; `Reviewed`, si la administración ya lo revisó.
/// </summary>
public sealed record GateEventDto(Guid Id, GateEventKind Kind, string Who, string Unit, string? Note, DateTimeOffset At, bool Voided, bool Offline = false, string? Review = null, bool Reviewed = false);

/// <summary>B2 «En el conjunto»: visita adentro. `Until`: fin de la visita (la frecuente, al final de su franja de hoy).</summary>
public sealed record GateInsideDto(Guid Id, string Name, string Unit, string? Plate, DateTimeOffset EnteredAt, DateTimeOffset? Until, bool Expired, bool UsesParking);

/// <summary>Avisos de lo que pasa en portería (E05). El registro ya quedó guardado cuando se avisa.</summary>
public interface IGateNotifier
{
    /// <summary>Al residente: su visita entró. Si la autorizó por llamada, a toda la unidad.</summary>
    Task VisitArrivedAsync(GateEvent entry, Visit visit, bool onFoot, CancellationToken ct);
    /// <summary>A la administración: entró un vehículo que sigue por aprobar.</summary>
    Task UnapprovedVehicleAsync(GateEvent entry, CancellationToken ct);
    /// <summary>A la administración: entrada por urgencia.</summary>
    Task EmergencyAsync(GateEvent entry, CancellationToken ct);
}

public static class GateErrors
{
    public static readonly Error NoComplex = new(ErrorKind.Forbidden, "Tu cuenta no tiene un conjunto asignado");
    public static readonly Error NotFound = new(ErrorKind.NotFound, "No se encontró el registro");
    public static readonly Error CannotEnter = new(ErrorKind.Conflict, "No autorizado: busca de nuevo para ver el motivo.");
    public static readonly Error VisitorsBlocked = new(ErrorKind.Conflict, "No autorizado: la unidad tiene los visitantes bloqueados. Solo entran urgencias.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Corrígelo con «Corregir un registro».");
}
