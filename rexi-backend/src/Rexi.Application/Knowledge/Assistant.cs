using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Knowledge;

namespace Rexi.Application.Knowledge;

internal static class AssistantDay
{
    /// <summary>El día de hoy en Colombia y el momento en que empieza el siguiente.</summary>
    public static (DateOnly Day, DateTimeOffset ResetsAt) Of(DateTimeOffset now)
    {
        var day = ColombiaDate.Of(now);
        return (day, new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-5)));
    }
}

// ───────────── Residente ─────────────

/// <summary>Si el bot responde, cuántas preguntas quedan hoy y sobre qué conjuntos puede preguntar.</summary>
public sealed record GetAssistantStatusQuery : IRequest<Result<AssistantStatusDto>>;

public sealed class GetAssistantStatusHandler(
    IAssistantRepository repo, IResidentRepository residents, IResidentialRepository complexes, IEmbeddingService embeddings, AssistantOptions options, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetAssistantStatusQuery, Result<AssistantStatusDto>>
{
    public async Task<Result<AssistantStatusDto>> Handle(GetAssistantStatusQuery r, CancellationToken ct)
    {
        var (day, resetsAt) = AssistantDay.Of(clock.GetUtcNow());
        var mine = new List<AssistantComplexDto>();
        foreach (var id in (await MyUnits.OfAsync(residents, user, ct)).Select(m => m.ComplexId).Distinct())
            if (await complexes.GetComplexAsync(id, ct) is { } c) mine.Add(new AssistantComplexDto(c.Id, c.Name));
        var used = user.UserId is { } uid ? await repo.UsedTodayAsync(uid, day, ct) : 0;
        return Result.Success(new AssistantStatusDto(embeddings.Available, options.DailyLimit, Math.Max(0, options.DailyLimit - used), resetsAt, mine));
    }
}

/// <summary><paramref name="ComplexId"/> es opcional: quien vive en un solo conjunto no lo elige.</summary>
public sealed record AskAssistantCommand(string? Question, Guid? ComplexId) : IRequest<Result<AssistantReplyDto>>;

public sealed class AskAssistantValidator : AbstractValidator<AskAssistantCommand>
{
    public AskAssistantValidator()
    {
        RuleFor(x => x.Question).Must(q => q?.Trim().Length >= 3).WithMessage("Escribe tu pregunta").OverridePropertyName("question");
        RuleFor(x => x.Question).MaximumLength(AssistantOptions.MaxQuestion).WithMessage($"Usa máximo {AssistantOptions.MaxQuestion} caracteres").OverridePropertyName("question");
    }
}

/// <summary>
/// Responde solo con lo que dicen los documentos vigentes del conjunto. Orden: datos de otras personas (no se envían a la IA) → límite del día →
/// búsqueda → si nada se parece lo suficiente no se llama al modelo → respuesta, que sin una fuente válida se descarta.
/// </summary>
public sealed class AskAssistantHandler(
    IAssistantRepository repo, IResidentRepository residents, IEmbeddingService embeddings, IAnswerService answers, AssistantOptions options, ICurrentUser user, TimeProvider clock,
    ILogger<AskAssistantHandler> logger) : IRequestHandler<AskAssistantCommand, Result<AssistantReplyDto>>
{
    public async Task<Result<AssistantReplyDto>> Handle(AskAssistantCommand r, CancellationToken ct)
    {
        var mine = (await MyUnits.OfAsync(residents, user, ct)).Select(m => m.ComplexId).Distinct().ToList();
        if (user.UserId is not { } userId || mine.Count == 0 || r.ComplexId is { } wanted && !mine.Contains(wanted))
            return Result.Failure<AssistantReplyDto>(AssistantErrors.NoComplex);
        var complexId = r.ComplexId ?? mine[0];
        var question = r.Question!.Trim();
        var (day, resetsAt) = AssistantDay.Of(clock.GetUtcNow());

        if (AssistantGuard.AsksAboutOthers(question))
            return Result.Success(await ReplyAsync(AnswerKind.PersonalData, userId, day, ct));
        if (!embeddings.Available) return Result.Failure<AssistantReplyDto>(AssistantErrors.Unavailable);
        if (!await repo.TakeQuestionAsync(userId, day, options.DailyLimit, ct))
            return Result.Failure<AssistantReplyDto>(AssistantErrors.DailyLimit(options.DailyLimit, resetsAt));

        try
        {
            var vector = await embeddings.EmbedQuestionAsync(question, ct);
            var found = (await repo.SearchAsync(complexId, vector, embeddings.Model, AssistantOptions.Fragments, ct)).Where(f => f.Similarity >= options.MinSimilarity).ToList();
            if (found.Count == 0) return Result.Success(await NotFoundAsync(complexId, question, userId, day, ct));

            var answer = await answers.AnswerAsync(question, found, ct);
            await repo.AddTokensAsync(userId, day, answer.InputTokens, answer.OutputTokens, ct);
            if (answer.Kind == AnswerKind.PersonalData) return Result.Success(await ReplyAsync(AnswerKind.PersonalData, userId, day, ct));

            var sources = answer.Sources.Where(i => i >= 0 && i < found.Count).Distinct().Select(i => found[i]).ToList();
            if (answer.Kind == AnswerKind.NotFound || sources.Count == 0 || string.IsNullOrWhiteSpace(answer.Text))
                return Result.Success(await NotFoundAsync(complexId, question, userId, day, ct));

            var citations = sources.Select(s => new CitationDto(s.DocumentId, s.Title, s.Version, s.Section, s.Page)).Distinct().ToList();
            return Result.Success(await ReplyAsync(AnswerKind.Answered, userId, day, ct, answer.Text.Trim(), citations));
        }
        catch (AssistantUnavailableException ex)
        {
            logger.LogWarning(ex, "El bot no pudo responder");
            await repo.ReturnQuestionAsync(userId, day, ct);
            return Result.Failure<AssistantReplyDto>(AssistantErrors.Unavailable);
        }
    }

    private async Task<AssistantReplyDto> NotFoundAsync(Guid complexId, string question, Guid userId, DateOnly day, CancellationToken ct)
    {
        // El id es al azar a propósito: el que se usa por defecto lleva la hora y permitiría deducir quién preguntó.
        await repo.AddUnansweredAsync(new UnansweredQuestion { Id = Guid.NewGuid(), ComplexId = complexId, Text = AssistantGuard.Redact(question), AskedOn = day }, ct);
        return await ReplyAsync(AnswerKind.NotFound, userId, day, ct);
    }

    private async Task<AssistantReplyDto> ReplyAsync(AnswerKind kind, Guid userId, DateOnly day, CancellationToken ct, string? text = null, IReadOnlyList<CitationDto>? citations = null) =>
        new(kind, text, citations ?? [], Math.Max(0, options.DailyLimit - await repo.UsedTodayAsync(userId, day, ct)));
}

// ───────────── Administradora ─────────────

/// <summary>Las últimas preguntas que los documentos no responden, sin decir quién las hizo.</summary>
public sealed record ListUnansweredQuestionsQuery(Guid ComplexId) : IRequest<Result<UnansweredQuestionsDto>>;

public sealed class ListUnansweredQuestionsHandler(IAssistantRepository repo, IResidentialRepository complexes, IEmbeddingService embeddings, ICurrentUser user)
    : IRequestHandler<ListUnansweredQuestionsQuery, Result<UnansweredQuestionsDto>>
{
    private const int Latest = 100;

    public async Task<Result<UnansweredQuestionsDto>> Handle(ListUnansweredQuestionsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<UnansweredQuestionsDto>(access.Error!);
        var list = await repo.ListUnansweredAsync(r.ComplexId, Latest, ct);
        return Result.Success(new UnansweredQuestionsDto(embeddings.Available, list.Select(q => new UnansweredQuestionDto(q.Id, q.Text, q.AskedOn)).ToList()));
    }
}
