using Rexi.Domain.Common;
using Rexi.Domain.Pqrs;

namespace Rexi.Domain.Fines;

/// <summary>Estado de una multa (openspec/specs/fines; *Supuesto* hasta que el CEO apruebe el alcance).</summary>
public enum FineStatus
{
    /// <summary>Propuesta por el vigilante; sin valor ni efecto en la cuenta.</summary>
    PendingApproval,
    /// <summary>Aprobada con valor; el residente puede apelar dentro del plazo.</summary>
    Approved,
    InAppeal,
    /// <summary>Venció el plazo sin apelación, o se rechazó la apelación: se cobra en la siguiente cuota.</summary>
    Final,
    /// <summary>Va en una cuota enviada.</summary>
    Charged,
    Rejected,
    /// <summary>Apelación aceptada.</summary>
    Dismissed,
    Annulled,
}

public enum FineEventKind
{
    Proposed,
    Approved,
    Rejected,
    Appealed,
    AppealAccepted,
    AppealRejected,
    BecameFinal,
    Charged,
    /// <summary>La cuota en borrador que la incluía se anuló: vuelve a «Firme».</summary>
    Released,
    Annulled,
    /// <summary>La administración deshizo su última decisión.</summary>
    Undone,
}

/// <summary>Un paso del historial de la multa; no se edita.</summary>
public sealed class FineEvent : BaseEntity
{
    public Guid FineId { get; init; }
    public DateTimeOffset At { get; init; }
    public FineEventKind Kind { get; init; }
    /// <summary>Quién lo hizo, o «Sistema».</summary>
    public required string By { get; init; }
    public string? Reason { get; init; }
}

/// <summary>
/// Multa de una unidad (no de una persona). Máquina de estados: Por aprobar → Aprobada → (En apelación →) Firme → Cobrada;
/// Rechazada, Sin efecto y Anulada son finales. Cada transición devuelve su evento de historial, o null si no aplica.
/// <c>xmin</c> (en la base) hace que dos decisiones a la vez dejen una sola.
/// </summary>
public sealed class Fine : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public Guid UnitId { get; init; }
    /// <summary>La falta cometida, hasta 160 caracteres.</summary>
    public required string Offense { get; init; }
    public required string Description { get; init; }
    public string? EvidenceKey { get; init; }
    public Guid ProposedBy { get; init; }
    public required string ProposedByName { get; init; }
    public FineStatus Status { get; private set; } = FineStatus.PendingApproval;
    /// <summary>Lo fija la administración al aprobar.</summary>
    public decimal? Amount { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? DecisionReason { get; private set; }
    public string? AppealReason { get; private set; }
    public string? AppealFileKey { get; private set; }
    public DateTimeOffset? AppealedAt { get; private set; }
    public string? AppealResolution { get; private set; }
    public DateTimeOffset? FinalAt { get; private set; }
    /// <summary>La cuota que la cobra; se suelta si el borrador se anula.</summary>
    public Guid? FeeId { get; private set; }
    public List<FineEvent> Events { get; } = [];

    /// <summary>Fecha límite para apelar (días hábiles de Colombia desde la aprobación).</summary>
    public DateOnly? AppealDeadline => ApprovedAt is { } at ? FineRules.AppealDeadline(at) : null;

    public static bool IsFinalState(FineStatus s) => s is FineStatus.Rejected or FineStatus.Dismissed or FineStatus.Annulled or FineStatus.Charged;

    private FineEvent Log(FineEventKind kind, string by, string? reason, DateTimeOffset now) =>
        new() { FineId = Id, At = now, Kind = kind, By = by, Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim() };

    /// <summary>El evento «Proposed», para cuando se crea.</summary>
    public FineEvent Propose(DateTimeOffset now) => Log(FineEventKind.Proposed, ProposedByName, null, now);

    public FineEvent? Approve(decimal amount, string by, DateTimeOffset now)
    {
        if (Status != FineStatus.PendingApproval || amount <= 0) return null;
        Status = FineStatus.Approved;
        Amount = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
        ApprovedAt = now;
        return Log(FineEventKind.Approved, by, null, now);
    }

    public FineEvent? Reject(string reason, string by, DateTimeOffset now)
    {
        if (Status != FineStatus.PendingApproval || string.IsNullOrWhiteSpace(reason)) return null;
        Status = FineStatus.Rejected;
        DecisionReason = reason.Trim();
        return Log(FineEventKind.Rejected, by, reason, now);
    }

    /// <summary>Solo «Aprobada», dentro del plazo y una vez.</summary>
    public FineEvent? Appeal(string reason, string? fileKey, string by, DateTimeOffset now)
    {
        if (Status != FineStatus.Approved || AppealedAt is not null || FineRules.AppealExpired(this, now)) return null;
        Status = FineStatus.InAppeal;
        AppealReason = reason.Trim();
        AppealFileKey = fileKey;
        AppealedAt = now;
        return Log(FineEventKind.Appealed, by, reason, now);
    }

    public FineEvent? ResolveAppeal(bool accept, string reason, string by, DateTimeOffset now)
    {
        if (Status != FineStatus.InAppeal || string.IsNullOrWhiteSpace(reason)) return null;
        AppealResolution = reason.Trim();
        if (accept)
        {
            Status = FineStatus.Dismissed;
            return Log(FineEventKind.AppealAccepted, by, reason, now);
        }
        Status = FineStatus.Final;
        FinalAt = now;
        return Log(FineEventKind.AppealRejected, by, reason, now);
    }

    /// <summary>Pasa a «Firme» si venció el plazo sin apelación. Idempotente.</summary>
    public FineEvent? Firm(DateTimeOffset now)
    {
        if (Status != FineStatus.Approved || !FineRules.AppealExpired(this, now)) return null;
        Status = FineStatus.Final;
        FinalAt = now;
        return Log(FineEventKind.BecameFinal, "Sistema", null, now);
    }

    /// <summary>Anular: «Aprobada», «Firme» o en apelación, mientras no se haya cobrado en una cuota enviada.</summary>
    public FineEvent? Annul(string reason, string by, DateTimeOffset now)
    {
        if (Status is not (FineStatus.Approved or FineStatus.InAppeal or FineStatus.Final) || string.IsNullOrWhiteSpace(reason)) return null;
        Status = FineStatus.Annulled;
        DecisionReason = reason.Trim();
        FeeId = null;
        return Log(FineEventKind.Annulled, by, reason, now);
    }

    /// <summary>
    /// Deshace la última decisión (aprobar, rechazar o resolver la apelación). Anular no se deshace: ya soltó la multa de su cuota
    /// y podría cobrarse dos veces.
    /// </summary>
    public FineEvent? Undo(string by, DateTimeOffset now)
    {
        var last = Events.MaxBy(e => e.At);
        if (last is null || FeeId is not null || !UndoRules.Allows(last.By, last.At, by, now)) return null;
        switch (last.Kind)
        {
            case FineEventKind.Approved:
                Status = FineStatus.PendingApproval;
                Amount = null;
                ApprovedAt = null;
                break;
            case FineEventKind.Rejected:
                Status = FineStatus.PendingApproval;
                DecisionReason = null;
                break;
            case FineEventKind.AppealAccepted or FineEventKind.AppealRejected:
                Status = FineStatus.InAppeal;
                AppealResolution = null;
                FinalAt = null;
                break;
            default:
                return null;
        }
        return Log(FineEventKind.Undone, by, null, now);
    }

    /// <summary>La cuota en borrador la toma; sigue «Firme» hasta que se envíe.</summary>
    public bool Attach(Guid feeId)
    {
        if (Status != FineStatus.Final || FeeId is not null) return false;
        FeeId = feeId;
        return true;
    }

    /// <summary>El borrador se anuló: la multa se cobra en la siguiente cuota.</summary>
    public FineEvent? Release(DateTimeOffset now)
    {
        if (Status != FineStatus.Final || FeeId is null) return null;
        FeeId = null;
        return Log(FineEventKind.Released, "Sistema", null, now);
    }

    /// <summary>La cuota se envió.</summary>
    public FineEvent? Charge(DateTimeOffset now)
    {
        if (Status != FineStatus.Final || FeeId is null) return null;
        Status = FineStatus.Charged;
        return Log(FineEventKind.Charged, "Sistema", null, now);
    }
}

public static class FineRules
{
    /// <summary>*Supuesto*: 5 días hábiles; el plazo legal se confirma con el abogado (Ley 675, art. 59).</summary>
    public const int AppealBusinessDays = 5;

    public static DateOnly AppealDeadline(DateTimeOffset approvedAt) =>
        ColombiaHolidays.AddBusinessDays(PqrsRules.Day(approvedAt), AppealBusinessDays);

    /// <summary>El último día para apelar es el de la fecha límite, incluido.</summary>
    public static bool AppealExpired(Fine fine, DateTimeOffset now) =>
        fine.ApprovedAt is not { } at || PqrsRules.Day(now) > AppealDeadline(at);
}
