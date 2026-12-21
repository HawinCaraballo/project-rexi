using Rexi.Application.Common;
using Rexi.Domain.Announcements;
using Rexi.Domain.Surveys;

namespace Rexi.Application.Surveys;

public interface ISurveyRepository
{
    void Add(Survey survey);
    Task<Survey?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Survey>> ListAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Survey>> ListForComplexesAsync(IReadOnlyCollection<Guid> complexIds, CancellationToken ct);
    /// <summary>Abiertas cuya fecha de cierre ya llegó.</summary>
    Task<IReadOnlyList<Survey>> DueAsync(DateTimeOffset now, CancellationToken ct);
    /// <summary>Votos por opción de cada encuesta: solo conteos, nunca la unidad.</summary>
    Task<IReadOnlyList<OptionCount>> CountsAsync(IReadOnlyCollection<Guid> surveyIds, CancellationToken ct);
    /// <summary>La opción que votó cada unidad pedida, para que el residente vea su propio voto.</summary>
    Task<IReadOnlyList<UnitVote>> VotesOfUnitsAsync(IReadOnlyCollection<Guid> surveyIds, IReadOnlyCollection<Guid> unitIds, CancellationToken ct);
    Task<SurveyVote?> GetVoteAsync(Guid surveyId, Guid unitId, CancellationToken ct);
    void Add(SurveyVote vote);
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record OptionCount(Guid SurveyId, Guid OptionId, int Votes);

public sealed record UnitVote(Guid SurveyId, Guid UnitId, Guid OptionId);

/// <summary>Avisos de encuestas (app y correo). *Dato pendiente:* el canal; hoy queda en el log (ver centro-notificaciones).</summary>
public interface ISurveyNotifier
{
    Task PublishedAsync(Survey survey, int recipients, CancellationToken ct);
    Task ClosedAsync(Survey survey, CancellationToken ct);
}

public sealed record SurveyRowDto(Guid Id, string Question, SurveyStatus Status, DateTimeOffset ClosesAt, string Audience, int Votes, int Eligible, DateTimeOffset CreatedAt);

public sealed record OptionResultDto(Guid Id, string Text, int Votes, int Percent);

/// <summary>Resultados agregados: cuántas unidades votaron cada opción, sin decir cuál unidad votó cuál.</summary>
public sealed record SurveyDetailDto(
    Guid Id, string Question, SurveyStatus Status, DateTimeOffset ClosesAt, DateTimeOffset? ClosedAt, string Audience, string? CancelReason,
    IReadOnlyList<OptionResultDto> Options, int Votes, int Eligible, int Participation);

public sealed record MyOptionDto(Guid Id, string Text, int? Votes, int? Percent);

public sealed record MyUnitVoteDto(Guid UnitId, string Unit, Guid? VotedOptionId);

/// <summary>Lo que ve el residente. Los resultados salen solo al cerrar; cancelada, sin resultados y con el motivo.</summary>
public sealed record MySurveyDto(
    Guid Id, string Question, SurveyStatus Status, DateTimeOffset ClosesAt, bool CanVote, string? CancelReason,
    IReadOnlyList<MyOptionDto> Options, IReadOnlyList<MyUnitVoteDto> Units, int? Participation);

public static class SurveyErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta encuesta no existe. Actualiza la lista.");
    public static readonly Error NotOpen = new(ErrorKind.Conflict, "Esta encuesta ya cerró. Actualiza la lista.");
    public static readonly Error OutOfAudience = new(ErrorKind.Forbidden, "Esta encuesta no es para tu unidad.");
    public static readonly Error OptionNotFound = new(ErrorKind.Validation, "Elige una de las opciones.");
}
