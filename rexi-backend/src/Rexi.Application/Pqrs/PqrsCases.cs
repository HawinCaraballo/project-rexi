using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Residential;

namespace Rexi.Application.Pqrs;

/// <summary>Cómo se muestra una PQRS: etiqueta de la unidad, plazo, quién respondió y a cuál está enlazada.</summary>
internal static class PqrsView
{
    public static async Task<Dictionary<Guid, string>> UnitLabelsAsync(IResidentRepository residents, IEnumerable<Guid> complexIds, CancellationToken ct)
    {
        var labels = new Dictionary<Guid, string>();
        foreach (var c in complexIds.Distinct())
            foreach (var u in await residents.UnitsAsync(c, ct)) labels[u.Id] = u.Label;
        return labels;
    }

    public static string? Responsible(PqrsCase p) =>
        p.Events.Where(e => e.Kind is PqrsEventKind.Answer or PqrsEventKind.Note).OrderBy(e => e.At).LastOrDefault()?.By;

    public static PqrsRowDto Row(PqrsCase p, Dictionary<Guid, string> units, DateTimeOffset now) =>
        new(p.Id, p.Number, units.GetValueOrDefault(p.UnitId, ""), p.Type, p.Category, p.Status, p.Reopened, p.CreatedAt,
            p.Pending ? PqrsRules.Deadline(p, now) : null, PqrsRules.AutoCloseOn(p), Responsible(p));

    public static async Task<PqrsDetailDto> DetailAsync(
        PqrsCase p, IPqrsRepository repo, IResidentRepository residents, DateTimeOffset now, CancellationToken ct)
    {
        var units = await UnitLabelsAsync(residents, [p.ComplexId], ct);
        var linked = p.LinkedToId is { } l ? (await repo.NumbersAsync([l], ct)).GetValueOrDefault(l) : null;
        return new PqrsDetailDto(
            p.Id, p.Number, units.GetValueOrDefault(p.UnitId, ""), p.AuthorName, p.Type, p.Category, p.Text, p.Status, p.Reopened, linked, p.CreatedAt,
            p.Pending ? PqrsRules.Deadline(p, now) : null, PqrsRules.AutoCloseOn(p), p.Closure, p.ClosedAt,
            p.Events.OrderBy(e => e.At).Select(e => new PqrsEventDto(e.At, e.Kind, e.By, e.Text)).ToList());
    }

    public static PqrsEvent Event(PqrsCase p, PqrsEventKind kind, string by, string? text, DateTimeOffset now)
    {
        var e = new PqrsEvent { CaseId = p.Id, At = now, Kind = kind, By = by, Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim() };
        p.Events.Add(e);
        return e;
    }

    public static void Close(PqrsCase p, PqrsClosure closure, string by, DateTimeOffset now, IPqrsRepository repo)
    {
        p.Status = PqrsStatus.Closed;
        p.Closure = closure;
        p.ClosedAt = now;
        repo.Add(Event(p, PqrsEventKind.Closed, by, null, now));
    }
}

/// <summary>Las unidades donde el usuario es residente (sin retirar): sus PQRS son las de esas unidades.</summary>
internal static class MyUnits
{
    public static async Task<IReadOnlyList<Resident>> OfAsync(IResidentRepository residents, ICurrentUser user, CancellationToken ct) =>
        user.UserId is { } uid ? (await residents.OfUserAsync(uid, ct)).Where(r => r.Account != ResidentAccount.Retired).ToList() : [];

    public static async Task<(PqrsCase? Case, Resident? Me)> FindAsync(
        IPqrsRepository repo, IResidentRepository residents, ICurrentUser user, Guid id, CancellationToken ct)
    {
        var mine = await OfAsync(residents, user, ct);
        var p = await repo.GetAsync(id, ct);
        var me = p is null ? null : mine.FirstOrDefault(r => r.UnitId == p.UnitId);
        return me is null ? (null, null) : (p, me);
    }
}

// ───────────── Administradora (A6 PQRS) ─────────────

/// <summary>CU-1.08.06: la bandeja, de la más antigua a la más reciente, con el plazo de cada una.</summary>
public sealed record GetPqrsInboxQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<PqrsRowDto>>>;

public sealed class GetPqrsInboxHandler(IPqrsRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetPqrsInboxQuery, Result<IReadOnlyList<PqrsRowDto>>>
{
    public async Task<Result<IReadOnlyList<PqrsRowDto>>> Handle(GetPqrsInboxQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<PqrsRowDto>>(access.Error!);
        var now = clock.GetUtcNow();
        var units = await PqrsView.UnitLabelsAsync(residents, [r.ComplexId], ct);
        IReadOnlyList<PqrsRowDto> rows = (await repo.ListAsync(r.ComplexId, ct)).OrderBy(p => p.CreatedAt).Select(p => PqrsView.Row(p, units, now)).ToList();
        return Result.Success(rows);
    }
}

public sealed record GetPqrsQuery(Guid ComplexId, Guid Id) : IRequest<Result<PqrsDetailDto>>;

public sealed class GetPqrsHandler(IPqrsRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetPqrsQuery, Result<PqrsDetailDto>>
{
    public async Task<Result<PqrsDetailDto>> Handle(GetPqrsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<PqrsDetailDto>(access.Error!);
        var p = await repo.GetAsync(r.Id, ct);
        if (p is null || p.ComplexId != r.ComplexId) return Result.Failure<PqrsDetailDto>(PqrsErrors.NotFound);
        return Result.Success(await PqrsView.DetailAsync(p, repo, residents, clock.GetUtcNow(), ct));
    }
}

/// <summary>CU-1.08.07: responder (queda respondida y el residente confirma o reabre) o dejar en trámite con nota opcional.</summary>
public sealed record AnswerPqrsCommand(Guid ComplexId, Guid Id, bool Answer, string? Text) : IRequest<Result>;

public sealed class AnswerPqrsValidator : AbstractValidator<AnswerPqrsCommand>
{
    public AnswerPqrsValidator()
    {
        RuleFor(x => x.Text).Must(t => !string.IsNullOrWhiteSpace(t)).When(x => x.Answer).WithMessage("Escribe la respuesta").OverridePropertyName("text");
        RuleFor(x => x.Text).MaximumLength(1200).WithMessage("Usa máximo 1.200 caracteres").OverridePropertyName("text");
    }
}

public sealed class AnswerPqrsHandler(
    IPqrsRepository repo, IResidentialRepository complexes, IIdentityService identity, IPqrsNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AnswerPqrsCommand, Result>
{
    public async Task<Result> Handle(AnswerPqrsCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var p = await repo.GetAsync(r.Id, ct);
        if (p is null || p.ComplexId != r.ComplexId) return Result.Failure(PqrsErrors.NotFound);
        if (!p.Pending) return Result.Failure(PqrsErrors.NotPending);
        var now = clock.GetUtcNow();
        var by = (await identity.FindByIdAsync(user.UserId!.Value, ct))?.FullName ?? "";
        var e = PqrsView.Event(p, r.Answer ? PqrsEventKind.Answer : PqrsEventKind.Note, by, r.Text, now);
        repo.Add(e);
        if (r.Answer)
        {
            p.Status = PqrsStatus.Answered;
            p.AnsweredAt = now;
        }
        else p.Status = PqrsStatus.InProgress;
        await repo.SaveChangesAsync(ct);
        await notifier.UpdatedAsync(p, e, ct);
        return Result.Success();
    }
}

// ───────────── Residente (C5 PQRS) ─────────────

/// <summary>C5 Mis PQRS: primero lo que necesita algo del residente, luego lo abierto y al final lo cerrado.</summary>
public sealed record GetMyPqrsQuery : IRequest<Result<IReadOnlyList<PqrsRowDto>>>;

public sealed class GetMyPqrsHandler(IPqrsRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyPqrsQuery, Result<IReadOnlyList<PqrsRowDto>>>
{
    public async Task<Result<IReadOnlyList<PqrsRowDto>>> Handle(GetMyPqrsQuery r, CancellationToken ct)
    {
        var mine = await MyUnits.OfAsync(residents, user, ct);
        var now = clock.GetUtcNow();
        var units = await PqrsView.UnitLabelsAsync(residents, mine.Select(m => m.ComplexId), ct);
        var list = await repo.ListByUnitsAsync(mine.Select(m => m.UnitId).Distinct().ToList(), ct);
        static int Order(PqrsCase p) => p.Status switch { PqrsStatus.Answered => 0, PqrsStatus.Closed => 2, _ => 1 };
        IReadOnlyList<PqrsRowDto> rows = list.OrderBy(Order).ThenByDescending(p => p.CreatedAt).Select(p => PqrsView.Row(p, units, now)).ToList();
        return Result.Success(rows);
    }
}

public sealed record GetMyPqrsDetailQuery(Guid Id) : IRequest<Result<PqrsDetailDto>>;

public sealed class GetMyPqrsDetailHandler(IPqrsRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyPqrsDetailQuery, Result<PqrsDetailDto>>
{
    public async Task<Result<PqrsDetailDto>> Handle(GetMyPqrsDetailQuery r, CancellationToken ct)
    {
        var (p, _) = await MyUnits.FindAsync(repo, residents, user, r.Id, ct);
        if (p is null) return Result.Failure<PqrsDetailDto>(PqrsErrors.NotFound);
        return Result.Success(await PqrsView.DetailAsync(p, repo, residents, clock.GetUtcNow(), ct));
    }
}

/// <summary>CU-1.08.05: radicar. Solo quien vive en la unidad; no hay opción anónima. Puede quedar enlazada a una ya reabierta.</summary>
public sealed record FilePqrsCommand(Guid? UnitId, PqrsType? Type, PqrsCategory? Category, string? Text, Guid? LinkedToId) : IRequest<Result<FiledPqrsDto>>;

public sealed class FilePqrsValidator : AbstractValidator<FilePqrsCommand>
{
    public FilePqrsValidator()
    {
        RuleFor(x => x.Type).NotNull().WithMessage("Elige el tipo").OverridePropertyName("type");
        RuleFor(x => x.Category).NotNull().WithMessage("Elige la categoría").OverridePropertyName("category");
        RuleFor(x => x.Text).Must(t => (t ?? "").Trim().Length >= 12).WithMessage("Cuenta qué pasa, con al menos una frase").OverridePropertyName("text");
        RuleFor(x => x.Text).MaximumLength(1000).WithMessage("Usa máximo 1.000 caracteres").OverridePropertyName("text");
    }
}

public sealed class FilePqrsHandler(IPqrsRepository repo, IResidentRepository residents, IPqrsNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<FilePqrsCommand, Result<FiledPqrsDto>>
{
    public async Task<Result<FiledPqrsDto>> Handle(FilePqrsCommand r, CancellationToken ct)
    {
        var mine = (await MyUnits.OfAsync(residents, user, ct)).Where(m => m.Account == ResidentAccount.Active && m.LivesInUnit).ToList();
        var me = r.UnitId is { } u ? mine.FirstOrDefault(m => m.UnitId == u) : mine.FirstOrDefault();
        if (me is null) return Result.Failure<FiledPqrsDto>(PqrsErrors.NotLiving);
        if (r.LinkedToId is { } l && (await repo.GetAsync(l, ct))?.UnitId != me.UnitId) return Result.Failure<FiledPqrsDto>(PqrsErrors.NotFound);
        var now = clock.GetUtcNow();
        var year = PqrsRules.Day(now).Year;
        var p = new PqrsCase
        {
            ComplexId = me.ComplexId, Year = year, Sequence = await repo.NextSequenceAsync(me.ComplexId, year, ct), UnitId = me.UnitId,
            AuthorResidentId = me.Id, AuthorUserId = user.UserId!.Value, AuthorName = me.FullName, Type = r.Type!.Value, Category = r.Category!.Value,
            Text = r.Text!.Trim(), Status = PqrsStatus.Received, LinkedToId = r.LinkedToId, CreatedAt = now, DeadlineFrom = now,
        };
        PqrsView.Event(p, PqrsEventKind.Filed, me.FullName, null, now);
        repo.Add(p);
        await repo.SaveChangesAsync(ct);
        await notifier.ArrivedAsync(p, ct);
        return Result.Success(new FiledPqrsDto(p.Id, p.Number, PqrsRules.Deadline(p, now).Due));
    }
}

/// <summary>CU-1.08.08-01: «Sí, quedó resuelta» la cierra. El aviso ofrece deshacer.</summary>
public sealed record ConfirmPqrsCommand(Guid Id) : IRequest<Result>;

public sealed class ConfirmPqrsHandler(IPqrsRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ConfirmPqrsCommand, Result>
{
    public async Task<Result> Handle(ConfirmPqrsCommand r, CancellationToken ct)
    {
        var (p, me) = await MyUnits.FindAsync(repo, residents, user, r.Id, ct);
        if (p is null) return Result.Failure(PqrsErrors.NotFound);
        if (p.Status != PqrsStatus.Answered) return Result.Failure(PqrsErrors.NotAnswered);
        PqrsView.Close(p, PqrsClosure.Resident, me!.FullName, clock.GetUtcNow(), repo);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Deshacer el cierre que hizo el residente, mientras se ve el aviso (*Supuesto*: hasta 10 minutos).</summary>
public sealed record UndoConfirmPqrsCommand(Guid Id) : IRequest<Result>;

public sealed class UndoConfirmPqrsHandler(IPqrsRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UndoConfirmPqrsCommand, Result>
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    public async Task<Result> Handle(UndoConfirmPqrsCommand r, CancellationToken ct)
    {
        var (p, _) = await MyUnits.FindAsync(repo, residents, user, r.Id, ct);
        if (p is null) return Result.Failure(PqrsErrors.NotFound);
        if (p.Status != PqrsStatus.Closed || p.Closure != PqrsClosure.Resident || p.ClosedAt is not { } at || clock.GetUtcNow() - at > Window)
            return Result.Failure(PqrsErrors.CannotUndo);
        var closed = p.Events.Where(e => e.Kind == PqrsEventKind.Closed).OrderBy(e => e.At).Last();
        p.Events.Remove(closed);
        repo.Remove(closed);
        p.Status = PqrsStatus.Answered;
        p.Closure = null;
        p.ClosedAt = null;
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>CU-1.08.08-02 y -04: reabrir una sola vez, contando qué quedó pendiente. Vuelve a la bandeja con plazo nuevo.</summary>
public sealed record ReopenPqrsCommand(Guid Id, string? Text) : IRequest<Result>;

public sealed class ReopenPqrsValidator : AbstractValidator<ReopenPqrsCommand>
{
    public ReopenPqrsValidator()
    {
        RuleFor(x => x.Text).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Cuenta qué quedó pendiente").OverridePropertyName("text");
        RuleFor(x => x.Text).MaximumLength(600).WithMessage("Usa máximo 600 caracteres").OverridePropertyName("text");
    }
}

public sealed class ReopenPqrsHandler(IPqrsRepository repo, IResidentRepository residents, IPqrsNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ReopenPqrsCommand, Result>
{
    public async Task<Result> Handle(ReopenPqrsCommand r, CancellationToken ct)
    {
        var (p, me) = await MyUnits.FindAsync(repo, residents, user, r.Id, ct);
        if (p is null) return Result.Failure(PqrsErrors.NotFound);
        if (p.Status != PqrsStatus.Answered) return Result.Failure(PqrsErrors.NotAnswered);
        if (p.Reopened) return Result.Failure(PqrsErrors.AlreadyReopened);
        var now = clock.GetUtcNow();
        repo.Add(PqrsView.Event(p, PqrsEventKind.Reopened, me!.FullName, r.Text, now));
        p.Status = PqrsStatus.Received;
        p.Reopened = true;
        p.DeadlineFrom = now;
        p.AnsweredAt = null;
        p.AlertedAt = null;
        await repo.SaveChangesAsync(ct);
        await notifier.ArrivedAsync(p, ct);
        return Result.Success();
    }
}

// ───────────── Worker ─────────────

/// <summary>
/// Lo corre el worker cada hora: cierra las respondidas a los 5 días (CU-1.08.08-06), cierra las del arrendatario
/// que ya no tiene vínculo con la unidad (-07) y avisa a la administradora a los 10 días hábiles sin respuesta (CU-1.08.06-05).
/// </summary>
public sealed record RunPqrsDeadlinesCommand : IRequest<int>;

public sealed class RunPqrsDeadlinesHandler(IPqrsRepository repo, IResidentRepository residents, IPqrsNotifier notifier, TimeProvider clock)
    : IRequestHandler<RunPqrsDeadlinesCommand, int>
{
    public async Task<int> Handle(RunPqrsDeadlinesCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = PqrsRules.Day(now);
        var changed = 0;
        var alerts = new List<(PqrsCase, PqrsDeadline)>();
        foreach (var p in await repo.OpenAsync(ct))
        {
            var author = await residents.GetAsync(p.AuthorResidentId, ct);
            if (author is { Account: ResidentAccount.Retired, Relation: ResidentRelation.Tenant })
            {
                PqrsView.Close(p, PqrsClosure.ContractEnded, "Cierre por fin de contrato", now, repo);
                changed++;
            }
            else if (PqrsRules.AutoCloseOn(p) is { } day && today >= day)
            {
                PqrsView.Close(p, PqrsClosure.Automatic, "Cierre automático", now, repo);
                changed++;
            }
            else if (p.Pending && p.AlertedAt is null && PqrsRules.Deadline(p, now) is { State: not PqrsDeadlineState.OnTime } d)
            {
                p.AlertedAt = now;
                alerts.Add((p, d));
                changed++;
            }
        }
        await repo.SaveChangesAsync(ct);
        foreach (var (p, d) in alerts) await notifier.DueSoonAsync(p, d, ct);
        return changed;
    }
}
