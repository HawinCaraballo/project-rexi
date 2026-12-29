using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Announcements;
using Rexi.Domain.Residential;
using Rexi.Domain.Surveys;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Surveys;

// Encuestas (openspec/changes/encuestas-votaciones; *Supuesto* hasta que el CEO apruebe el alcance). Consultivas, no vinculantes.

internal static class SurveyView
{
    public static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });

    public static int Pct(int part, int whole) => whole == 0 ? 0 : (int)Math.Round(part * 100m / whole, MidpointRounding.AwayFromZero);

    /// <summary>Unidades activas de la audiencia: la base de la participación.</summary>
    public static async Task<Dictionary<Guid, Guid>> AudienceUnitsAsync(IResidentialRepository complexes, Survey s, CancellationToken ct) =>
        (await complexes.GetUnitEntitiesAsync(s.ComplexId, ct)).Where(u => u.IsActive && s.Includes(u.TowerId)).ToDictionary(u => u.Id, u => u.TowerId);

    public static async Task<string> AudienceTextAsync(IResidentialRepository complexes, Survey s, CancellationToken ct)
    {
        if (s.Audience != AudienceKind.Towers) return "Todo el conjunto";
        var towers = (await complexes.GetTowerEntitiesAsync(s.ComplexId, ct)).Where(t => s.TowerIds.Contains(t.Id)).Select(t => t.Name).Order();
        return string.Join(" y ", towers);
    }

    public static IReadOnlyList<OptionResultDto> Results(Survey s, IEnumerable<OptionCount> counts)
    {
        var by = counts.Where(c => c.SurveyId == s.Id).ToDictionary(c => c.OptionId, c => c.Votes);
        var total = by.Values.Sum();
        return s.Options.OrderBy(o => o.Position).Select(o => new OptionResultDto(o.Id, o.Text, by.GetValueOrDefault(o.Id), Pct(by.GetValueOrDefault(o.Id), total))).ToList();
    }

    public static async Task<SurveyDetailDto> DetailAsync(ISurveyRepository repo, IResidentialRepository complexes, Survey s, CancellationToken ct)
    {
        var options = Results(s, await repo.CountsAsync([s.Id], ct));
        var votes = options.Sum(o => o.Votes);
        var eligible = (await AudienceUnitsAsync(complexes, s, ct)).Count;
        return new SurveyDetailDto(
            s.Id, s.Question, s.Status, s.ClosesAt, s.ClosedAt, await AudienceTextAsync(complexes, s, ct), s.CancelReason, options, votes, eligible, Pct(votes, eligible));
    }

    public static async Task<Result<Survey>> OfComplexAsync(ISurveyRepository repo, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<Survey>(access.Error!);
        var s = await repo.GetAsync(id, ct);
        return s is null || s.ComplexId != complexId ? Result.Failure<Survey>(SurveyErrors.NotFound) : Result.Success(s);
    }
}

// ───────────── Administradora ─────────────

public sealed record CreateSurveyCommand(
    Guid ComplexId, string? Question, IReadOnlyList<string>? Options, AudienceKind Audience, IReadOnlyList<Guid>? TowerIds, DateTimeOffset? ClosesAt)
    : IRequest<Result<SurveyDetailDto>>;

public sealed class CreateSurveyValidator : AbstractValidator<CreateSurveyCommand>
{
    public CreateSurveyValidator()
    {
        RuleFor(x => x.Question).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe la pregunta").OverridePropertyName("question");
        RuleFor(x => x.Question).MaximumLength(200).WithMessage("Usa máximo 200 caracteres").OverridePropertyName("question");
        RuleFor(x => x.Options).Must(o => o is not null && o.Count(t => !string.IsNullOrWhiteSpace(t)) is >= 2 and <= 10)
            .WithMessage("Escribe entre 2 y 10 opciones").OverridePropertyName("options");
        RuleFor(x => x.Options).Must(o => o is null || o.All(t => (t ?? "").Length <= 100)).WithMessage("Cada opción usa máximo 100 caracteres").OverridePropertyName("options");
        RuleFor(x => x.Options).Must(o => o is null || o.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim().ToLowerInvariant()).Distinct().Count() == o.Count(t => !string.IsNullOrWhiteSpace(t)))
            .WithMessage("Las opciones no pueden repetirse").OverridePropertyName("options");
        RuleFor(x => x.Audience).Must(a => a is AudienceKind.Complex or AudienceKind.Towers).WithMessage("Elige todo el conjunto o una torre").OverridePropertyName("audience");
        RuleFor(x => x.TowerIds).Must(t => t is { Count: > 0 }).When(x => x.Audience == AudienceKind.Towers).WithMessage("Elige una torre").OverridePropertyName("audience");
        RuleFor(x => x.ClosesAt).NotNull().WithMessage("Elige la fecha de cierre").OverridePropertyName("closesAt");
    }
}

public sealed class CreateSurveyHandler(
    ISurveyRepository repo, IResidentialRepository complexes, IResidentRepository residents, ISurveyNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateSurveyCommand, Result<SurveyDetailDto>>
{
    public async Task<Result<SurveyDetailDto>> Handle(CreateSurveyCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<SurveyDetailDto>(access.Error!);
        var now = clock.GetUtcNow();
        if (r.ClosesAt!.Value <= now) throw SurveyView.Field("closesAt", "Debe ser una fecha futura");
        var towers = (await complexes.GetTowerEntitiesAsync(r.ComplexId, ct)).Select(t => t.Id).ToHashSet();
        if (r.Audience == AudienceKind.Towers && r.TowerIds!.Any(t => !towers.Contains(t))) throw SurveyView.Field("audience", "Elige una torre del conjunto");

        var survey = new Survey
        {
            ComplexId = r.ComplexId,
            Question = r.Question!.Trim(),
            Audience = r.Audience,
            TowerIds = r.Audience == AudienceKind.Towers ? [.. r.TowerIds!] : [],
            // La web manda la hora de Colombia (-05:00) y PostgreSQL solo guarda UTC.
            ClosesAt = r.ClosesAt.Value.ToUniversalTime(),
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = user.UserId,
        };
        var position = 0;
        foreach (var text in r.Options!.Where(t => !string.IsNullOrWhiteSpace(t)))
            survey.Options.Add(new SurveyOption { SurveyId = survey.Id, Text = text.Trim(), Position = position++ });

        var units = await SurveyView.AudienceUnitsAsync(complexes, survey, ct);
        if (units.Count == 0) throw SurveyView.Field("audience", "Nadie la va a recibir. Cambia la audiencia.");
        repo.Add(survey);
        await repo.SaveChangesAsync(ct);

        var recipients = (await residents.ListAsync(r.ComplexId, ct))
            .Where(p => p.Account == ResidentAccount.Active && p.UserId is not null && units.ContainsKey(p.UnitId)).Select(p => p.UserId!.Value).Distinct().Count();
        await notifier.PublishedAsync(survey, recipients, ct);
        return Result.Success(await SurveyView.DetailAsync(repo, complexes, survey, ct));
    }
}

public sealed record ListSurveysQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<SurveyRowDto>>>;

public sealed class ListSurveysHandler(ISurveyRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListSurveysQuery, Result<IReadOnlyList<SurveyRowDto>>>
{
    public async Task<Result<IReadOnlyList<SurveyRowDto>>> Handle(ListSurveysQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<SurveyRowDto>>(access.Error!);
        var surveys = await repo.ListAsync(r.ComplexId, ct);
        var counts = await repo.CountsAsync(surveys.Select(s => s.Id).ToList(), ct);
        var units = (await complexes.GetUnitEntitiesAsync(r.ComplexId, ct)).Where(u => u.IsActive).ToList();
        var rows = new List<SurveyRowDto>();
        foreach (var s in surveys.OrderByDescending(s => s.CreatedAt))
            rows.Add(new SurveyRowDto(
                s.Id, s.Question, s.Status, s.ClosesAt, await SurveyView.AudienceTextAsync(complexes, s, ct),
                counts.Where(c => c.SurveyId == s.Id).Sum(c => c.Votes), units.Count(u => s.Includes(u.TowerId)), s.CreatedAt));
        return Result.Success<IReadOnlyList<SurveyRowDto>>(rows);
    }
}

public sealed record GetSurveyQuery(Guid ComplexId, Guid Id) : IRequest<Result<SurveyDetailDto>>;

public sealed class GetSurveyHandler(ISurveyRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<GetSurveyQuery, Result<SurveyDetailDto>>
{
    public async Task<Result<SurveyDetailDto>> Handle(GetSurveyQuery r, CancellationToken ct)
    {
        var found = await SurveyView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        return found.IsFailure ? Result.Failure<SurveyDetailDto>(found.Error!) : Result.Success(await SurveyView.DetailAsync(repo, complexes, found.Value!, ct));
    }
}

public sealed record CloseSurveyCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class CloseSurveyHandler(ISurveyRepository repo, IResidentialRepository complexes, ISurveyNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CloseSurveyCommand, Result>
{
    public async Task<Result> Handle(CloseSurveyCommand r, CancellationToken ct)
    {
        var found = await SurveyView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        if (!found.Value!.Close(clock.GetUtcNow())) return Result.Failure(SurveyErrors.NotOpen);
        await repo.SaveChangesAsync(ct);
        await notifier.ClosedAsync(found.Value, ct);
        return Result.Success();
    }
}

public sealed record CancelSurveyCommand(Guid ComplexId, Guid Id, string? Reason) : IRequest<Result>;

public sealed class CancelSurveyValidator : AbstractValidator<CancelSurveyCommand>
{
    public CancelSurveyValidator() =>
        RuleFor(x => x.Reason).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el motivo")
            .MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("reason");
}

public sealed class CancelSurveyHandler(ISurveyRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CancelSurveyCommand, Result>
{
    public async Task<Result> Handle(CancelSurveyCommand r, CancellationToken ct)
    {
        var found = await SurveyView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        if (!found.Value!.Cancel(r.Reason!, clock.GetUtcNow())) return Result.Failure(SurveyErrors.NotOpen);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Cierra las abiertas cuya fecha llegó (cada minuto). Si otra operación se adelantó, la deja para la próxima vuelta.</summary>
public sealed record CloseDueSurveysCommand : IRequest<int>;

public sealed class CloseDueSurveysHandler(ISurveyRepository repo, ISurveyNotifier notifier, TimeProvider clock) : IRequestHandler<CloseDueSurveysCommand, int>
{
    public async Task<int> Handle(CloseDueSurveysCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var closed = 0;
        foreach (var s in await repo.DueAsync(now, ct))
        {
            if (!s.Close(now)) continue;
            try
            {
                await repo.SaveChangesAsync(ct);
            }
            catch (ConflictException)
            {
                continue;
            }
            await notifier.ClosedAsync(s, ct);
            closed++;
        }
        return closed;
    }
}

// ───────────── Residente ─────────────

internal static class MySurveys
{
    /// <summary>Unidades de quien pregunta que entran en la audiencia: viven en ella y no están retiradas.</summary>
    public static async Task<List<Resident>> EligibleAsync(
        IReadOnlyList<Resident> mine, IResidentialRepository complexes, Survey s, CancellationToken ct)
    {
        var here = mine.Where(m => m.ComplexId == s.ComplexId && m.LivesInUnit).ToList();
        if (here.Count == 0) return [];
        var towerOf = (await complexes.GetUnitEntitiesAsync(s.ComplexId, ct)).ToDictionary(u => u.Id, u => u.TowerId);
        return here.Where(m => s.Includes(towerOf.GetValueOrDefault(m.UnitId))).DistinctBy(m => m.UnitId).ToList();
    }
}

/// <summary>Las encuestas de mis conjuntos que incluyen alguna de mis unidades.</summary>
public sealed record ListMySurveysQuery : IRequest<Result<IReadOnlyList<MySurveyDto>>>;

public sealed class ListMySurveysHandler(
    ISurveyRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListMySurveysQuery, Result<IReadOnlyList<MySurveyDto>>>
{
    public async Task<Result<IReadOnlyList<MySurveyDto>>> Handle(ListMySurveysQuery r, CancellationToken ct)
    {
        var mine = await MyUnits.OfAsync(residents, user, ct);
        var surveys = await repo.ListForComplexesAsync(mine.Select(m => m.ComplexId).Distinct().ToList(), ct);
        var ids = surveys.Select(s => s.Id).ToList();
        var counts = await repo.CountsAsync(ids, ct);
        var votes = await repo.VotesOfUnitsAsync(ids, mine.Select(m => m.UnitId).Distinct().ToList(), ct);
        var labels = new Dictionary<Guid, string>();
        var now = clock.GetUtcNow();
        var rows = new List<MySurveyDto>();
        foreach (var s in surveys.OrderByDescending(s => s.CreatedAt))
        {
            var eligible = await MySurveys.EligibleAsync(mine, complexes, s, ct);
            if (eligible.Count == 0) continue;
            foreach (var u in await residents.UnitsAsync(s.ComplexId, ct)) labels[u.Id] = u.Label;
            var closed = s.Status == SurveyStatus.Closed;
            var results = SurveyView.Results(s, counts).ToDictionary(o => o.Id);
            var voted = results.Values.Sum(o => o.Votes);
            var units = (await SurveyView.AudienceUnitsAsync(complexes, s, ct)).Count;
            rows.Add(new MySurveyDto(
                s.Id, s.Question, s.Status, s.ClosesAt, s.AcceptsVotes(now), s.CancelReason,
                s.Options.OrderBy(o => o.Position).Select(o => new MyOptionDto(o.Id, o.Text, closed ? results[o.Id].Votes : null, closed ? results[o.Id].Percent : null)).ToList(),
                eligible.Select(e => new MyUnitVoteDto(e.UnitId, labels.GetValueOrDefault(e.UnitId, ""), votes.FirstOrDefault(v => v.SurveyId == s.Id && v.UnitId == e.UnitId)?.OptionId)).ToList(),
                closed ? SurveyView.Pct(voted, units) : null));
        }
        return Result.Success<IReadOnlyList<MySurveyDto>>(rows);
    }
}

/// <summary>Vota (o cambia el voto) por una unidad. Con más de una unidad en la audiencia, <c>UnitId</c> es obligatorio.</summary>
public sealed record VoteSurveyCommand(Guid Id, Guid? OptionId, Guid? UnitId) : IRequest<Result>;

public sealed class VoteSurveyValidator : AbstractValidator<VoteSurveyCommand>
{
    public VoteSurveyValidator() => RuleFor(x => x.OptionId).NotNull().WithMessage("Elige una opción").OverridePropertyName("optionId");
}

public sealed class VoteSurveyHandler(
    ISurveyRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<VoteSurveyCommand, Result>
{
    public async Task<Result> Handle(VoteSurveyCommand r, CancellationToken ct)
    {
        var mine = await MyUnits.OfAsync(residents, user, ct);
        var s = await repo.GetAsync(r.Id, ct);
        // Una encuesta de otro conjunto es «no existe»; una de este conjunto fuera de mi audiencia es 403.
        if (s is null || mine.All(m => m.ComplexId != s.ComplexId)) return Result.Failure(SurveyErrors.NotFound);
        var eligible = await MySurveys.EligibleAsync(mine, complexes, s, ct);
        if (eligible.Count == 0) return Result.Failure(SurveyErrors.OutOfAudience);

        Guid unitId;
        if (r.UnitId is { } chosen)
        {
            if (eligible.All(e => e.UnitId != chosen)) return Result.Failure(SurveyErrors.OutOfAudience);
            unitId = chosen;
        }
        else if (eligible.Count == 1) unitId = eligible[0].UnitId;
        else throw SurveyView.Field("unitId", "Elige la unidad");

        // Cerrada, cancelada o ya pasó la fecha de cierre aunque el trabajador no la marque todavía: 409.
        var now = clock.GetUtcNow();
        if (!s.AcceptsVotes(now)) return Result.Failure(SurveyErrors.NotOpen);
        if (s.Options.All(o => o.Id != r.OptionId!.Value)) return Result.Failure(SurveyErrors.OptionNotFound);

        if (await repo.GetVoteAsync(s.Id, unitId, ct) is { } existing)
        {
            existing.OptionId = r.OptionId!.Value;
            existing.VotedAt = now;
        }
        else repo.Add(new SurveyVote { SurveyId = s.Id, UnitId = unitId, OptionId = r.OptionId!.Value, VotedAt = now });
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}
