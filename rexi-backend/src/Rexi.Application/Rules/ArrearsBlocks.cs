using MediatR;
using Rexi.Application.Finance;
using Rexi.Application.Reports;
using Rexi.Application.Residential;
using Rexi.Domain.Finance;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Residential;
using Rexi.Domain.Rules;

namespace Rexi.Application.Rules;

/// <summary>Valores efectivos de las reglas de un conjunto (lo guardado o, sin fila, el valor de partida).</summary>
public sealed class RuleSet
{
    private readonly Dictionary<string, RuleStateDto> states;

    private RuleSet(Dictionary<string, RuleStateDto> states) => this.states = states;

    public static RuleSet From(IEnumerable<ComplexRuleSetting> saved)
    {
        var byId = saved.ToDictionary(s => s.RuleId);
        return new(RuleCatalog.All.ToDictionary(d => d.Id, d => RuleValues.State(d, byId.GetValueOrDefault(d.Id))));
    }

    public static async Task<RuleSet> LoadAsync(IRuleRepository rules, Guid complexId, CancellationToken ct) =>
        From(await rules.SettingsAsync(complexId, ct));

    public bool On(string id) => states[id].Active;

    public int Value(string id) => states[id].Value;

    public int VisitMaxHours => Value(RuleCatalog.VisitMaxHours);
    public int VisitorParking => Value(RuleCatalog.VisitorParking);
    public bool RequireDocument => On(RuleCatalog.VisitorDocument);
    public int OverdueToBlock => Value(RuleCatalog.OverdueToBlock);
    public int NoticeDays => Value(RuleCatalog.NoticeDays);
    public bool VehicleAlert => On(RuleCatalog.VehicleAlert);

    public IReadOnlyList<string> ActiveArrears => RuleCatalog.Arrears.Where(On).ToList();
}

/// <summary>
/// Estado de mora de una unidad frente a las reglas (CU-1.09.06). Una regla aplica si está activa, la unidad llega al
/// umbral y ya pasó el aviso previo. Un comprobante en validación la suspende. Al quedar al día se quita de inmediato,
/// porque se calcula en cada consulta.
/// </summary>
public sealed record UnitArrears(int Overdue, bool Validating, IReadOnlyDictionary<string, DateOnly> AppliesFrom, RuleSet Rules, DateOnly Today)
{
    private bool Reaches => Overdue >= Rules.OverdueToBlock;

    private bool Due(string rule) =>
        Rules.On(rule) && Reaches && AppliesFrom.TryGetValue(rule, out var from) && from <= Today;

    public bool Applies(string rule) => Due(rule) && !Validating;

    public bool Suspended(string rule) => Due(rule) && Validating;

    public bool BlocksVisitors => Applies(RuleCatalog.BlockVisitors);
    public bool BlocksBookings => Applies(RuleCatalog.BlockBookings);
    public bool NoteAtGate => Applies(RuleCatalog.ArrearsNoteAtGate);
}

public static class ArrearsBlocks
{
    public static async Task<UnitArrears> ForUnitAsync(
        IRuleRepository rules, IFinanceRepository finance, Guid complexId, Guid unitId, DateOnly today, CancellationToken ct, RuleSet? set = null)
    {
        set ??= await RuleSet.LoadAsync(rules, complexId, ct);
        if (set.ActiveArrears.Count == 0) return new(0, false, new Dictionary<string, DateOnly>(), set, today);
        var fees = await finance.GetSentFeesForUnitAsync(unitId, ct);
        var payments = await finance.GetAllPaymentsForUnitAsync(unitId, ct);
        var account = AccountBuilder.Build(unitId, "", "", ResidentRelation.Owner, fees, payments, today);
        var notices = (await rules.NoticesAsync(complexId, ct)).Where(n => n.UnitId == unitId).ToDictionary(n => n.RuleId, n => n.AppliesFrom);
        return new(account.OverdueCount, payments.Any(p => p.Status == PaymentStatus.InValidation), notices, set, today);
    }

    /// <summary>Reglas de mora que el residente siente y que Mi cuenta le explica.</summary>
    public static readonly IReadOnlyList<string> ResidentFacing = [RuleCatalog.BlockBookings, RuleCatalog.BlockVisitors];

    /// <summary>
    /// Mora del residente para Mi cuenta (CU-1.02.06-03 y -04). Si la unidad ya llegó al umbral y la tarea diaria aún no
    /// creó el aviso, la fecha es la que ese aviso tendrá: hoy + días de aviso.
    /// </summary>
    public static async Task<AccountArrearsDto> ForResidentAsync(
        IRuleRepository rules, Guid complexId, Guid unitId, AccountDto account, DateOnly today, CancellationToken ct)
    {
        var set = await RuleSet.LoadAsync(rules, complexId, ct);
        var active = ResidentFacing.Where(set.On).ToList();
        var notices = active.Count == 0
            ? new Dictionary<string, DateOnly>()
            : (await rules.NoticesAsync(complexId, ct)).Where(n => n.UnitId == unitId).ToDictionary(n => n.RuleId, n => n.AppliesFrom);
        var unit = new UnitArrears(account.OverdueCount, account.ValidatingAmount > 0, notices, set, today);
        var reaches = account.OverdueCount >= set.OverdueToBlock;
        var from = active.ToDictionary(r => r, r => notices.TryGetValue(r, out var d) ? d : today.AddDays(set.NoticeDays));
        var upcoming = reaches ? active.Where(r => from[r] > today).ToList() : [];
        return new(
            set.OverdueToBlock, set.NoticeDays, active,
            active.Where(unit.Applies).ToList(), active.Where(unit.Suspended).ToList(),
            upcoming, upcoming.Count > 0 ? upcoming.Min(r => from[r]) : null);
    }
}

/// <summary>Aviso al residente antes de un bloqueo por mora (app y correo). *Dato pendiente:* proveedor de correo y notificaciones.</summary>
public interface IArrearsNotifier
{
    Task BlockNoticeAsync(Guid complexId, Guid unitId, IReadOnlyList<string> rules, DateOnly appliesFrom, CancellationToken ct);
}

/// <summary>
/// CU-1.09.06: tarea diaria (y al cambiar una regla). Avisa a las unidades que llegan al umbral con cada regla de mora
/// activa; el bloqueo aplica desde hoy + días de aviso. Borra los avisos de las que salieron del umbral o de reglas
/// apagadas, para que si vuelven a caer se avise otra vez.
/// </summary>
public sealed record SyncArrearsNoticesCommand(Guid? ComplexId = null) : IRequest<ArrearsSyncResult>;

public sealed record ArrearsSyncResult(int Notified, int Lifted);

public sealed class SyncArrearsNoticesHandler(
    IRuleRepository rules, IResidentialRepository repo, IAssemblyReportSource source, IArrearsNotifier notifier, TimeProvider clock)
    : IRequestHandler<SyncArrearsNoticesCommand, ArrearsSyncResult>
{
    public async Task<ArrearsSyncResult> Handle(SyncArrearsNoticesCommand request, CancellationToken ct)
    {
        var today = PqrsRules.Day(clock.GetUtcNow());
        var ids = request.ComplexId is { } one ? [one] : await rules.ComplexIdsAsync(ct);
        int notified = 0, lifted = 0;
        foreach (var complexId in ids)
        {
            var (n, l) = await SyncAsync(complexId, today, ct);
            notified += n;
            lifted += l;
        }
        if (notified + lifted > 0) await rules.SaveChangesAsync(ct);
        return new(notified, lifted);
    }

    private async Task<(int Notified, int Lifted)> SyncAsync(Guid complexId, DateOnly today, CancellationToken ct)
    {
        var set = await RuleSet.LoadAsync(rules, complexId, ct);
        var notices = await rules.NoticesAsync(complexId, ct);
        var active = set.ActiveArrears;
        var reaching = new HashSet<Guid>();
        if (active.Count > 0)
        {
            var fees = await source.SentFeesAsync(complexId, ct);
            var payments = await source.PaymentsAsync(complexId, ct);
            var feesBy = fees.ToLookup(f => f.UnitId);
            var paysBy = payments.ToLookup(p => p.UnitId);
            foreach (var u in (await repo.GetUnitEntitiesAsync(complexId, ct)).Where(u => u.IsActive))
            {
                var account = AccountBuilder.Build(u.Id, "", u.Number, ResidentRelation.Owner, feesBy[u.Id].ToList(), paysBy[u.Id].ToList(), today);
                if (account.OverdueCount >= set.OverdueToBlock) reaching.Add(u.Id);
            }
        }

        var lifted = 0;
        foreach (var n in notices.Where(n => !active.Contains(n.RuleId) || !reaching.Contains(n.UnitId)))
        {
            rules.Remove(n);
            lifted++;
        }

        var notified = 0;
        var appliesFrom = today.AddDays(set.NoticeDays);
        var has = notices.Select(n => (n.UnitId, n.RuleId)).ToHashSet();
        foreach (var unitId in reaching)
        {
            var missing = active.Where(r => !has.Contains((unitId, r))).ToList();
            if (missing.Count == 0) continue;
            foreach (var r in missing)
                rules.Add(new ArrearsNotice { ComplexId = complexId, UnitId = unitId, RuleId = r, NotifiedOn = today, AppliesFrom = appliesFrom });
            await notifier.BlockNoticeAsync(complexId, unitId, missing.Select(r => RuleCatalog.Find(r)!.Name).ToList(), appliesFrom, ct);
            notified++;
        }
        return (notified, lifted);
    }
}
