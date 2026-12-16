using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Reports;
using Rexi.Application.Residential;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Residential;
using Rexi.Domain.Rules;

namespace Rexi.Application.Rules;

public interface IRuleRepository
{
    Task<IReadOnlyList<ComplexRuleSetting>> SettingsAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<RuleChange>> HistoryAsync(Guid complexId, CancellationToken ct);
    void Add(ComplexRuleSetting setting);
    void Add(RuleChange change);
    Task<IReadOnlyList<ArrearsNotice>> NoticesAsync(Guid complexId, CancellationToken ct);
    void Add(ArrearsNotice notice);
    void Remove(ArrearsNotice notice);
    Task<IReadOnlyList<Guid>> ComplexIdsAsync(CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed record RuleStateDto(string Id, RuleKind Kind, RuleRisk Risk, bool Active, int Value);

/// <summary>Unidad con cuotas vencidas hoy, para «Hoy afecta a…» y la vista previa de cada umbral.</summary>
public sealed record OverdueUnitDto(string Unit, int Overdue);

/// <summary>A8 Reglas del conjunto. <c>Today</c> es el día de Bogotá, para «aplica desde hoy + días de aviso».</summary>
public sealed record ComplexRulesDto(DateOnly Today, IReadOnlyList<RuleStateDto> Rules, IReadOnlyList<OverdueUnitDto> OverdueUnits);

public sealed record RuleChangeDto(Guid Id, string Rule, string Change, string By, DateTimeOffset At);

public static class RuleErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esa regla no existe. Actualiza la página.");
}

/// <summary>Valores efectivos de las reglas de un conjunto: lo guardado o, sin fila, el valor de partida.</summary>
public static class RuleValues
{
    public static RuleStateDto State(RuleDefinition d, ComplexRuleSetting? s) =>
        new(d.Id, d.Kind, d.Risk, s?.Active ?? d.DefaultActive, s?.Value ?? d.DefaultValue);

    public static async Task<IReadOnlyList<OverdueUnitDto>> OverdueUnitsAsync(
        IResidentialRepository repo, IAssemblyReportSource source, Guid complexId, DateOnly today, CancellationToken ct)
    {
        var fees = await source.SentFeesAsync(complexId, ct);
        if (fees.Count == 0) return [];
        var payments = await source.PaymentsAsync(complexId, ct);
        var towers = (await repo.GetTowerEntitiesAsync(complexId, ct)).ToDictionary(t => t.Id, t => t.Name);
        var feesBy = fees.ToLookup(f => f.UnitId);
        var paysBy = payments.ToLookup(p => p.UnitId);
        return (await repo.GetUnitEntitiesAsync(complexId, ct))
            .Where(u => u.IsActive)
            .Select(u => (u, a: AccountBuilder.Build(u.Id, "", u.Number, ResidentRelation.Owner, feesBy[u.Id].ToList(), paysBy[u.Id].ToList(), today)))
            .Where(x => x.a.OverdueCount > 0)
            .Select(x => new OverdueUnitDto(DocumentFormat.Unit(towers.GetValueOrDefault(x.u.TowerId, ""), x.u.Number), x.a.OverdueCount))
            .OrderBy(x => x.Unit, StringComparer.Ordinal)
            .ToList();
    }
}

public sealed record GetComplexRulesQuery(Guid ComplexId) : IRequest<Result<ComplexRulesDto>>;

public sealed class GetComplexRulesHandler(IResidentialRepository repo, IRuleRepository rules, IAssemblyReportSource source, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetComplexRulesQuery, Result<ComplexRulesDto>>
{
    public async Task<Result<ComplexRulesDto>> Handle(GetComplexRulesQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ComplexRulesDto>(loaded.Error!);
        var today = PqrsRules.Day(clock.GetUtcNow());
        var saved = (await rules.SettingsAsync(request.ComplexId, ct)).ToDictionary(s => s.RuleId);
        var states = RuleCatalog.All.Select(d => RuleValues.State(d, saved.GetValueOrDefault(d.Id))).ToList();
        return Result.Success(new ComplexRulesDto(today, states, await RuleValues.OverdueUnitsAsync(repo, source, request.ComplexId, today, ct)));
    }
}

/// <summary>
/// CU-1.09.02 a .04: activar, desactivar o cambiar el valor de una regla. Las de riesgo alto piden confirmar el reglamento
/// y la nota de mora además la autorización de los residentes; el servidor rechaza la activación sin ellas.
/// </summary>
public sealed record ChangeRuleCommand(Guid ComplexId, string RuleId, bool? Active, int? Value, bool ConfirmBylaws, bool ConfirmAuthorization)
    : IRequest<Result<RuleStateDto>>;

public sealed class ChangeRuleHandler(IResidentialRepository repo, IRuleRepository rules, IIdentityService identity, ICurrentUser user, TimeProvider clock, ISender sender)
    : IRequestHandler<ChangeRuleCommand, Result<RuleStateDto>>
{
    private static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });

    public async Task<Result<RuleStateDto>> Handle(ChangeRuleCommand r, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, r.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<RuleStateDto>(loaded.Error!);
        if (RuleCatalog.Find(r.RuleId) is not { } def) return Result.Failure<RuleStateDto>(RuleErrors.NotFound);

        var setting = (await rules.SettingsAsync(r.ComplexId, ct)).FirstOrDefault(s => s.RuleId == def.Id);
        var before = RuleValues.State(def, setting);
        string change;
        bool active = before.Active;
        int value = before.Value;
        if (def.Kind == RuleKind.Switch)
        {
            if (r.Active is not { } next) throw Field("active", "Elige si la regla queda activa");
            if (next == before.Active) return Result.Success(before);
            if (next && def.Risk == RuleRisk.High && !r.ConfirmBylaws) throw Field("confirmBylaws", "Confirma que el reglamento la prevé");
            if (next && def.NeedsAuthorization && !r.ConfirmAuthorization) throw Field("confirmAuthorization", "Confirma la autorización de los residentes");
            active = next;
            change = next ? "Activada" : "Desactivada";
        }
        else
        {
            if (r.Value is not { } next || def.Options is not { } options || !options.Contains(next)) throw Field("value", "Elige una de las opciones");
            if (next == before.Value) return Result.Success(before);
            value = next;
            change = $"De {def.Format(before.Value)} a {def.Format(next)}";
        }

        var now = clock.GetUtcNow();
        if (setting is null)
        {
            setting = new ComplexRuleSetting { ComplexId = r.ComplexId, RuleId = def.Id };
            rules.Add(setting);
        }
        setting.Active = active;
        setting.Value = value;
        setting.UpdatedAt = now;
        var by = (await identity.FindByIdAsync(user.UserId!.Value, ct))?.FullName ?? "";
        rules.Add(new RuleChange
        {
            ComplexId = r.ComplexId,
            RuleId = def.Id,
            RuleName = def.Name,
            Change = change,
            ByUserId = user.UserId.Value,
            ByName = by,
            At = now,
            ConfirmedBylaws = active && def.Risk == RuleRisk.High && r.ConfirmBylaws,
            ConfirmedAuthorization = active && def.NeedsAuthorization && r.ConfirmAuthorization,
        });
        await rules.SaveChangesAsync(ct);
        // CU-1.09.06: al activar una regla de mora o bajar el umbral, el aviso sale hoy; al apagar, se borran los avisos.
        await sender.Send(new SyncArrearsNoticesCommand(r.ComplexId), ct);
        return Result.Success(RuleValues.State(def, setting));
    }
}

/// <summary>CU-1.09.05: historial de reglas, del más reciente al más antiguo. Solo lectura.</summary>
public sealed record GetRuleHistoryQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<RuleChangeDto>>>;

public sealed class GetRuleHistoryHandler(IResidentialRepository repo, IRuleRepository rules, ICurrentUser user)
    : IRequestHandler<GetRuleHistoryQuery, Result<IReadOnlyList<RuleChangeDto>>>
{
    public async Task<Result<IReadOnlyList<RuleChangeDto>>> Handle(GetRuleHistoryQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<RuleChangeDto>>(loaded.Error!);
        var rows = (await rules.HistoryAsync(request.ComplexId, ct))
            .OrderByDescending(c => c.At)
            .Select(c => new RuleChangeDto(c.Id, c.RuleName, c.Change, c.ByName, c.At))
            .ToList();
        return Result.Success<IReadOnlyList<RuleChangeDto>>(rows);
    }
}
