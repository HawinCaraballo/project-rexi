using Rexi.Application.Common;
using Rexi.Domain.Fines;

namespace Rexi.Application.Fines;

/// <summary>Lo que el repositorio entrega para una lista, ya proyectado en una sola consulta (sin cargar entidades).</summary>
public sealed record FineRowData(
    Guid Id, Guid UnitId, string Offense, FineStatus Status, decimal? Amount, DateTimeOffset CreatedAt, DateTimeOffset? ApprovedAt,
    string ProposedByName, DateTimeOffset? AppealedAt, string? AppealReason, bool HasAppealFile, bool HasEvidence);

public interface IFineRepository
{
    void Add(Fine fine);
    void Add(FineEvent e);

    /// <summary>Con su historial, para decidir o mostrar el detalle.</summary>
    Task<Fine?> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Página de la administración, filtrable por estado y por unidades (las de una torre). Orden estable <c>(created_at, id)</c>.</summary>
    Task<(IReadOnlyList<FineRowData> Rows, int Total)> ListAsync(
        Guid complexId, FineStatus? status, IReadOnlyCollection<Guid>? unitIds, bool newestFirst, int page, int pageSize, CancellationToken ct);

    Task<int> CountAsync(Guid complexId, FineStatus status, CancellationToken ct);

    /// <summary>Las multas de esas unidades que el residente puede ver (sin «Por aprobar» ni «Rechazada»), de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<FineRowData>> VisibleToResidentAsync(IReadOnlyCollection<Guid> unitIds, CancellationToken ct);

    /// <summary>Bandeja de apelaciones: de la más antigua a la más reciente.</summary>
    Task<IReadOnlyList<FineRowData>> AppealsAsync(Guid complexId, CancellationToken ct);

    /// <summary>Las que propuso ese vigilante, de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<FineRowData>> ProposedByAsync(Guid complexId, Guid userId, CancellationToken ct);

    /// <summary>«Aprobada» de todos los conjuntos (con seguimiento) para pasar a «Firme» las que vencieron.</summary>
    Task<IReadOnlyList<Fine>> ApprovedAsync(Guid? complexId, CancellationToken ct);

    /// <summary>Las que se cobran en la siguiente cuota: «Firme» sin cuota, de las unidades del conjunto (con seguimiento).</summary>
    Task<IReadOnlyList<Fine>> UnbilledFinalAsync(Guid complexId, CancellationToken ct);

    /// <summary>Las ligadas a esas cuotas (con seguimiento) y las de esas cuotas ya enviadas, para mostrar el detalle.</summary>
    Task<IReadOnlyList<Fine>> OfFeesAsync(IEnumerable<Guid> feeIds, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Avisos de multas. *Dato pendiente*: app y correo; hoy solo quedan en el log.</summary>
public interface IFineNotifier
{
    /// <summary>A la administración: el vigilante propuso una multa.</summary>
    Task ProposedAsync(Fine fine, CancellationToken ct);

    /// <summary>Al residente: se aprobó una multa a su unidad.</summary>
    Task ApprovedAsync(Fine fine, CancellationToken ct);

    /// <summary>A la administración: el residente apeló.</summary>
    Task AppealedAsync(Fine fine, CancellationToken ct);

    /// <summary>Al residente: se resolvió su apelación (aceptada o rechazada, con el motivo).</summary>
    Task AppealResolvedAsync(Fine fine, bool accepted, CancellationToken ct);

    /// <summary>Al residente: la administración anuló la multa.</summary>
    Task AnnulledAsync(Fine fine, CancellationToken ct);
}

/// <summary>Fila de la lista de la administración, de «Mis multas» y de la bandeja de apelaciones.</summary>
public sealed record FineRowDto(
    Guid Id, string Unit, string Offense, FineStatus Status, decimal? Amount, DateTimeOffset ProposedAt, DateTimeOffset? ApprovedAt,
    DateOnly? AppealDeadline, string ProposedBy, DateTimeOffset? AppealedAt, string? AppealReason, bool HasAppealFile, bool HasEvidence);

public sealed record FineEventDto(DateTimeOffset At, FineEventKind Kind, string By, string? Reason);

/// <summary>
/// Detalle de una multa. <c>CanAppeal</c>: «Aprobada» y dentro del plazo. Al residente no se le manda el historial
/// ni lo que el vigilante vio; la administración sí.
/// </summary>
public sealed record FineDetailDto(
    Guid Id, string Unit, string Offense, string Description, FineStatus Status, decimal? Amount, string ProposedBy, DateTimeOffset ProposedAt,
    DateTimeOffset? ApprovedAt, DateOnly? AppealDeadline, string? DecisionReason, string? AppealReason, DateTimeOffset? AppealedAt,
    string? AppealResolution, bool HasEvidence, bool HasAppealFile, bool CanAppeal, IReadOnlyList<FineEventDto> Events);

/// <summary>Lista de la administración con el contador de «Por aprobar» que muestra la pantalla.</summary>
public sealed record FineListDto(PagedResult<FineRowDto> Page, int PendingApproval);

/// <summary>Cada multa que compone la línea «Multas» de una cuota.</summary>
public sealed record FineItemDto(string Offense, decimal Amount);

public static class FineErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta multa no existe. Actualiza la lista.");
    public static readonly Error UnitNotFound = new(ErrorKind.NotFound, "Esa unidad no existe en tu conjunto.");
    public static readonly Error AlreadyDecided = new(ErrorKind.Conflict, "Esta multa ya fue decidida. Actualiza la página.");
    public static readonly Error NotAppealable = new(ErrorKind.Conflict, "Esta multa ya no se puede apelar.");
    public static readonly Error AppealExpired = new(ErrorKind.Conflict, "El plazo para apelar esta multa terminó.");
    public static readonly Error AlreadyAppealed = new(ErrorKind.Conflict, "Esta multa ya se apeló. Solo se puede una vez.");
    public static readonly Error AppealResolved = new(ErrorKind.Conflict, "Esta apelación ya fue resuelta. Actualiza la página.");
    public static readonly Error AlreadyCharged = new(ErrorKind.Conflict, "Esta multa ya fue cobrada en una cuota enviada y no se puede anular.");
    public static readonly Error CannotAnnul = new(ErrorKind.Conflict, "Esta multa ya no se puede anular. Actualiza la página.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya no se puede deshacer. Actualiza la página.");
    public static readonly Error FileMissing = new(ErrorKind.NotFound, "Esta multa no tiene ese archivo.");
}
