using Rexi.Domain.Announcements;
using Rexi.Domain.Common;

namespace Rexi.Domain.Surveys;

// Encuestas (openspec/changes/encuestas-votaciones; *Supuesto* hasta que el CEO apruebe el alcance). Consultivas, no vinculantes.

public enum SurveyStatus
{
    Open,
    Closed,
    Cancelled,
}

/// <summary>Una opción de la encuesta, en el orden en que se escribió.</summary>
public sealed class SurveyOption : BaseEntity
{
    public Guid SurveyId { get; init; }
    public required string Text { get; init; }
    public int Position { get; init; }
}

/// <summary>
/// Voto de una unidad (no de una persona). La fila guarda la unidad solo para impedir el segundo voto; ningún endpoint
/// devuelve quién votó qué. Cambiar el voto actualiza esta fila y no deja historial, para proteger el secreto.
/// </summary>
public sealed class SurveyVote : BaseEntity
{
    public Guid SurveyId { get; init; }
    public Guid UnitId { get; init; }
    public Guid OptionId { get; set; }
    public DateTimeOffset VotedAt { get; set; }
}

/// <summary>
/// Encuesta del conjunto. Audiencia: todo el conjunto o unas torres. <c>xmin</c> (en la base) hace que un voto y el cierre
/// a la vez no se pisen: el voto en la ventana del cierre responde 409.
/// </summary>
public sealed class Survey : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public required string Question { get; init; }
    public AudienceKind Audience { get; init; }
    public List<Guid> TowerIds { get; init; } = [];
    public DateTimeOffset ClosesAt { get; init; }
    public SurveyStatus Status { get; private set; } = SurveyStatus.Open;
    public DateTimeOffset? ClosedAt { get; private set; }
    public string? CancelReason { get; private set; }
    public List<SurveyOption> Options { get; init; } = [];

    /// <summary>Acepta votos: abierta y antes de la fecha de cierre (aunque el trabajador aún no la marque cerrada).</summary>
    public bool AcceptsVotes(DateTimeOffset now) => Status == SurveyStatus.Open && now < ClosesAt;

    /// <summary>Si la audiencia incluye la unidad, según su torre.</summary>
    public bool Includes(Guid? towerId) => Audience != AudienceKind.Towers || (towerId is { } t && TowerIds.Contains(t));

    /// <summary>Cierra una encuesta abierta (antes de tiempo o al vencer). False si ya no estaba abierta.</summary>
    public bool Close(DateTimeOffset now)
    {
        if (Status != SurveyStatus.Open) return false;
        Status = SurveyStatus.Closed;
        ClosedAt = now;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Cancela una encuesta abierta con motivo: queda sin resultados. False si ya no estaba abierta o no hay motivo.</summary>
    public bool Cancel(string reason, DateTimeOffset now)
    {
        if (Status != SurveyStatus.Open || string.IsNullOrWhiteSpace(reason)) return false;
        Status = SurveyStatus.Cancelled;
        CancelReason = reason.Trim();
        ClosedAt = now;
        UpdatedAt = now;
        return true;
    }
}
