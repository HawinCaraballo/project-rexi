using System.Globalization;
using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Rules;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Rexi.Domain.Rules;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Finance;

// Interés de mora (openspec/changes/interes-de-mora). *Supuesto* hasta el concepto del abogado; apagado por defecto.

/// <summary>Tasa máxima legal mensual vigente (<c>LateInterest:MaxMonthlyPercent</c>). Cambia por periodo, por eso no está en el código.</summary>
public interface ILateInterestLimits
{
    /// <summary>Null si nadie la ha definido: sin ella no se puede activar el interés.</summary>
    decimal? MaxMonthlyPercent { get; }
}

public sealed record LateInterestDto(LateInterestKind Kind, decimal Value, DateOnly? StartsOn, int ReminderDays, decimal? MaxMonthlyPercent);

/// <summary>Cómo se calculó un tramo: la cuota vencida, su saldo, los días y la tasa.</summary>
public sealed record LateInterestLineDto(
    Guid SourceFeeId, string Period, DateOnly From, DateOnly To, int Days, decimal Base, LateInterestKind Kind, decimal Value, decimal Amount);

/// <summary>Interés corrido y aún sin cobrar; se suma a la próxima cuota, no al saldo de hoy.</summary>
public sealed record PendingLateInterestDto(decimal Amount, DateOnly CutOff, IReadOnlyList<LateInterestLineDto> Lines);

public static class LateInterestErrors
{
    public static readonly Error NoLimit = new(ErrorKind.Conflict,
        "Aún no se puede activar el interés de mora", "Falta definir la tasa máxima legal vigente.");
}

public static class LateInterestText
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-CO");

    public static string Describe(LateInterestKind kind, decimal value) => kind switch
    {
        LateInterestKind.MonthlyPercent => $"{value.ToString("0.###", Es)} % mensual simple",
        LateInterestKind.FixedPerDay => $"{Pesos(value)} por día de mora",
        _ => "Sin interés",
    };

    public static string Pesos(decimal value) => $"$ {value.ToString("#,0", Es)}";
}

public static class LateInterestBilling
{
    /// <summary>Interés sin cobrar de una unidad a la fecha de corte, por cuota vencida y tramo.</summary>
    public static IReadOnlyList<(Fee Source, LateInterestSegment Segment)> ForUnit(
        IReadOnlyList<Fee> sent, IReadOnlyList<Payment> payments, IReadOnlyList<LateInterestSetting> settings,
        IEnumerable<LateInterestLine> charged, DateOnly cutoff, decimal? max)
    {
        if (sent.Count == 0 || settings.All(s => s.Kind == LateInterestKind.Off)) return [];
        var chargedTo = charged.GroupBy(l => l.SourceFeeId).ToDictionary(g => g.Key, g => g.Max(l => l.To));
        var pending = AccountBuilder.Build(sent[0].UnitId, "", "", ResidentRelation.Owner, sent, payments, cutoff).Fees.ToDictionary(f => f.Id);
        return sent.Where(f => pending[f.Id].Overdue).OrderBy(f => f.Period)
            .SelectMany(f => LateInterestCalculator
                .For(LateInterestCalculator.Principal(f, pending[f.Id].Pending), f.DueDate, chargedTo.TryGetValue(f.Id, out var to) ? to : null, cutoff, settings, max)
                .Select(s => (f, s)))
            .ToList();
    }

    /// <summary>Lo mismo para todo el conjunto, por unidad (vista previa y generar cuotas).</summary>
    public static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<(Fee Source, LateInterestSegment Segment)>>> ForComplexAsync(
        IFinanceRepository finance, Guid complexId, DateOnly cutoff, decimal? max, CancellationToken ct)
    {
        var settings = await finance.GetLateInterestSettingsAsync(complexId, ct);
        if (settings.All(s => s.Kind == LateInterestKind.Off)) return new Dictionary<Guid, IReadOnlyList<(Fee, LateInterestSegment)>>();
        var fees = (await finance.GetSentFeesForComplexAsync(complexId, ct)).ToLookup(f => f.UnitId);
        var payments = (await finance.GetPaymentsForComplexAsync(complexId, ct)).ToLookup(p => p.UnitId);
        var lines = (await finance.GetLateInterestLinesAsync(complexId, null, ct)).ToLookup(l => l.UnitId);
        return fees.ToDictionary(g => g.Key, g => ForUnit(g.ToList(), payments[g.Key].ToList(), settings, lines[g.Key], cutoff, max));
    }

    public static LateInterestLine Line(Fee charging, Fee source, LateInterestSegment s) => new()
    {
        ComplexId = charging.ComplexId, UnitId = charging.UnitId, SourceFeeId = source.Id, FeeId = charging.Id,
        From = s.From, To = s.To, Days = s.Days, Base = s.Base, Kind = s.Kind, Value = s.Value, Amount = s.Amount,
    };

    /// <summary>Explica en la cuenta el interés ya cobrado en cada cuota y el que corre hasta hoy.</summary>
    public static async Task<AccountDto> AttachAsync(
        IFinanceRepository finance, Guid complexId, AccountDto account, IReadOnlyList<Fee> sent, IReadOnlyList<Payment> payments, DateOnly today, decimal? max, CancellationToken ct)
    {
        var settings = await finance.GetLateInterestSettingsAsync(complexId, ct);
        if (settings.Count == 0) return account;
        var lines = await finance.GetLateInterestLinesAsync(complexId, account.UnitId, ct);
        var periods = sent.ToDictionary(f => f.Id, f => f.Period);
        var byFee = lines.ToLookup(l => l.FeeId);
        var fees = account.Fees.Select(f => byFee.Contains(f.Id)
            ? f with
            {
                LateInterestItems = byFee[f.Id].OrderBy(l => l.From).Select(l => new LateInterestLineDto(
                    l.SourceFeeId, periods.GetValueOrDefault(l.SourceFeeId, ""), l.From, l.To, l.Days, l.Base, l.Kind, l.Value, l.Amount)).ToList(),
            }
            : f).ToList();
        var open = ForUnit(sent, payments, settings, lines, today, max);
        var pending = open.Count == 0 ? null : new PendingLateInterestDto(open.Sum(x => x.Segment.Amount), today,
            open.Select(x => new LateInterestLineDto(x.Source.Id, x.Source.Period, x.Segment.From, x.Segment.To, x.Segment.Days, x.Segment.Base, x.Segment.Kind, x.Segment.Value, x.Segment.Amount)).ToList());
        return account with { Fees = fees, PendingLateInterest = pending };
    }
}

public sealed record GetLateInterestQuery(Guid ComplexId) : IRequest<Result<LateInterestDto>>;

public sealed class GetLateInterestHandler(IResidentialRepository repo, IFinanceRepository finance, ILateInterestLimits limits, ICurrentUser user)
    : IRequestHandler<GetLateInterestQuery, Result<LateInterestDto>>
{
    public async Task<Result<LateInterestDto>> Handle(GetLateInterestQuery r, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, r.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<LateInterestDto>(loaded.Error!);
        return Result.Success(View((await finance.GetLateInterestSettingsAsync(r.ComplexId, ct)).LastOrDefault(), limits));
    }

    internal static LateInterestDto View(LateInterestSetting? s, ILateInterestLimits limits) => s is null
        ? new(LateInterestKind.Off, 0, null, LateInterestSetting.DefaultReminderDays, limits.MaxMonthlyPercent)
        : new(s.Kind, s.Value, s.Kind == LateInterestKind.Off ? null : s.StartsOn, s.ReminderDays, limits.MaxMonthlyPercent);
}

/// <summary>Rige desde hoy: los días anteriores conservan la configuración que tenían. Queda en el historial de reglas.</summary>
public sealed record SaveLateInterestCommand(Guid ComplexId, LateInterestKind? Kind, decimal? Value, int? ReminderDays) : IRequest<Result<LateInterestDto>>;

public sealed class SaveLateInterestValidator : AbstractValidator<SaveLateInterestCommand>
{
    public SaveLateInterestValidator()
    {
        RuleFor(x => x.Kind).Must(k => k is not null && Enum.IsDefined(k.Value)).WithMessage("Elige cómo se cobra el interés").OverridePropertyName("kind");
        RuleFor(x => x.Value).Must(v => v is > 0).When(x => x.Kind is LateInterestKind.MonthlyPercent or LateInterestKind.FixedPerDay)
            .WithMessage("Escribe un valor mayor a cero").OverridePropertyName("value");
        RuleFor(x => x.Value).Must(v => v is null || v <= 10_000_000).WithMessage("El valor es demasiado alto").OverridePropertyName("value");
        RuleFor(x => x.ReminderDays).Must(d => d is null or (>= 1 and <= 15)).WithMessage("Elige entre 1 y 15 días").OverridePropertyName("reminderDays");
    }
}

public sealed class SaveLateInterestHandler(
    IResidentialRepository repo, IFinanceRepository finance, IRuleRepository rules, ILateInterestLimits limits, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<SaveLateInterestCommand, Result<LateInterestDto>>
{
    /// <summary>Clave en el historial de reglas (E09).</summary>
    public const string RuleId = "interes-mora";

    public async Task<Result<LateInterestDto>> Handle(SaveLateInterestCommand r, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, r.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<LateInterestDto>(loaded.Error!);
        var kind = r.Kind!.Value;
        var value = kind switch
        {
            LateInterestKind.MonthlyPercent => Math.Round(r.Value!.Value, 3, MidpointRounding.AwayFromZero),
            LateInterestKind.FixedPerDay => FeeCalculator.Pesos(r.Value!.Value),
            _ => 0,
        };
        if (kind != LateInterestKind.Off)
        {
            if (limits.MaxMonthlyPercent is not { } max) return Result.Failure<LateInterestDto>(LateInterestErrors.NoLimit);
            if (value <= 0) throw Field("Escribe un valor mayor a cero");
            if (kind == LateInterestKind.MonthlyPercent && value > max)
                throw Field($"La tasa máxima legal es {LateInterestText.Describe(LateInterestKind.MonthlyPercent, max)}");
        }

        var before = (await finance.GetLateInterestSettingsAsync(r.ComplexId, ct)).LastOrDefault();
        var days = r.ReminderDays ?? before?.ReminderDays ?? LateInterestSetting.DefaultReminderDays;
        var sameInterest = (before?.Kind ?? LateInterestKind.Off) == kind && (before?.Value ?? 0) == value;
        var sameDays = (before?.ReminderDays ?? LateInterestSetting.DefaultReminderDays) == days;
        if (sameInterest && sameDays) return Result.Success(GetLateInterestHandler.View(before, limits));

        var now = clock.GetUtcNow();
        var by = (await identity.FindByIdAsync(user.UserId!.Value, ct))?.FullName ?? "";
        var setting = new LateInterestSetting
        {
            ComplexId = r.ComplexId, Kind = kind, Value = value, MaxMonthlyPercent = limits.MaxMonthlyPercent ?? 0, ReminderDays = days,
            StartsOn = ColombiaDate.Of(now), ByName = by, CreatedAt = now,
        };
        finance.AddLateInterestSetting(setting);
        void Log(string name, string change) => rules.Add(new RuleChange
            { ComplexId = r.ComplexId, RuleId = RuleId, RuleName = name, Change = change, ByUserId = user.UserId.Value, ByName = by, At = now });
        if (!sameInterest)
            Log("Interés de mora", $"De {LateInterestText.Describe(before?.Kind ?? LateInterestKind.Off, before?.Value ?? 0)} a {LateInterestText.Describe(kind, value)}");
        if (!sameDays) Log("Aviso antes del vencimiento", $"A {(days == 1 ? "1 día" : $"{days} días")} antes");
        await finance.SaveChangesAsync(ct);
        return Result.Success(GetLateInterestHandler.View(setting, limits));
    }

    private static ValidationException Field(string message) => new(new Dictionary<string, string[]> { ["value"] = [message] });
}

// ───────────── Recordatorios (CU-1.02.12) ─────────────

public interface IPaymentReminderNotifier
{
    /// <summary>A la unidad: su cuota está por vencer, con el valor y la fecha.</summary>
    Task DueSoonAsync(Fee fee, decimal pending, CancellationToken ct);
    /// <summary>A la unidad: su cuota venció; <paramref name="interest"/> dice el interés que empieza a correr, si hay.</summary>
    Task OverdueAsync(Fee fee, decimal pending, string? interest, CancellationToken ct);
}

/// <summary>Tarea diaria. Avisa una vez por cuota y tipo; no avisa si ya se pagó o hay un comprobante en validación.</summary>
public sealed record SendPaymentRemindersCommand(Guid? ComplexId = null) : IRequest<int>;

public sealed class SendPaymentRemindersHandler(IFinanceRepository finance, IRuleRepository rules, IPaymentReminderNotifier notifier, TimeProvider clock)
    : IRequestHandler<SendPaymentRemindersCommand, int>
{
    /// <summary>Al encender el aviso no se avisan cuotas que vencieron hace mucho.</summary>
    private const int OverdueWindow = 7;

    public async Task<int> Handle(SendPaymentRemindersCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = ColombiaDate.Of(now);
        var sent = 0;
        foreach (var complexId in r.ComplexId is { } one ? [one] : await rules.ComplexIdsAsync(ct))
        {
            var setting = (await finance.GetLateInterestSettingsAsync(complexId, ct)).LastOrDefault();
            var ahead = today.AddDays(setting?.ReminderDays ?? LateInterestSetting.DefaultReminderDays);
            var fees = await finance.GetSentFeesForComplexAsync(complexId, ct);
            var near = fees.Where(f => f.DueDate >= today.AddDays(-OverdueWindow) && f.DueDate <= ahead).ToList();
            if (near.Count == 0) continue;
            var done = await finance.GetRemindersAsync(near.Select(f => f.Id).ToList(), ct);
            var feesBy = fees.ToLookup(f => f.UnitId);
            var paysBy = (await finance.GetPaymentsForComplexAsync(complexId, ct)).ToLookup(p => p.UnitId);
            foreach (var fee in near)
            {
                var kind = fee.DueDate < today ? PaymentReminderKind.Overdue : PaymentReminderKind.DueSoon;
                if (done.Contains((fee.Id, kind))) continue;
                var account = AccountBuilder.Build(fee.UnitId, "", "", ResidentRelation.Owner, feesBy[fee.UnitId].ToList(), paysBy[fee.UnitId].ToList(), today);
                var pending = account.Fees.First(f => f.Id == fee.Id).Pending;
                if (pending <= 0 || account.ValidatingAmount > 0) continue;
                finance.AddReminder(new PaymentReminder { FeeId = fee.Id, Kind = kind, SentAt = now });
                if (kind == PaymentReminderKind.DueSoon) await notifier.DueSoonAsync(fee, pending, ct);
                else await notifier.OverdueAsync(fee, pending, setting is null or { Kind: LateInterestKind.Off } ? null : LateInterestText.Describe(setting.Kind, setting.Value), ct);
                await finance.SaveChangesAsync(ct);
                sent++;
            }
        }
        return sent;
    }
}
