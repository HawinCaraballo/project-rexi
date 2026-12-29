using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Gate;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Fines;
using Rexi.Domain.Pqrs;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Fines;

// Multas (openspec/specs/fines; *Supuesto* hasta que el CEO apruebe el alcance).

/// <summary>Cómo se muestra una multa y quién actúa.</summary>
internal static class FineView
{
    public static FineRowDto Row(FineRowData r, IReadOnlyDictionary<Guid, string> units) =>
        new(r.Id, units.GetValueOrDefault(r.UnitId, ""), r.Offense, r.Status, r.Amount, r.CreatedAt, r.ApprovedAt,
            r.ApprovedAt is { } at ? FineRules.AppealDeadline(at) : null, r.ProposedByName, r.AppealedAt, r.AppealReason, r.HasAppealFile, r.HasEvidence);

    public static FineDetailDto Detail(Fine f, string unit, DateTimeOffset now, bool forAdmin) =>
        new(f.Id, unit, f.Offense, f.Description, f.Status, f.Amount, f.ProposedByName, f.CreatedAt, f.ApprovedAt, f.AppealDeadline,
            f.DecisionReason, f.AppealReason, f.AppealedAt, f.AppealResolution, f.EvidenceKey is not null, f.AppealFileKey is not null,
            f.Status == FineStatus.Approved && f.AppealedAt is null && !FineRules.AppealExpired(f, now),
            forAdmin ? f.Events.OrderBy(e => e.At).Select(e => new FineEventDto(e.At, e.Kind, e.By, e.Reason)).ToList() : []);

    public static async Task<string> ActorAsync(IIdentityService identity, ICurrentUser user, CancellationToken ct) =>
        user.UserId is { } id ? (await identity.FindByIdAsync(id, ct))?.FullName ?? "" : "";

    public static async Task<Dictionary<Guid, string>> LabelsAsync(IResidentRepository residents, Guid complexId, CancellationToken ct) =>
        (await residents.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);

    /// <summary>La multa de la administración: del conjunto o «no existe».</summary>
    public static async Task<Result<(Fine Fine, string Unit)>> OfComplexAsync(
        IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<(Fine, string)>(access.Error!);
        var fine = await repo.GetAsync(id, ct);
        if (fine is null || fine.ComplexId != complexId) return Result.Failure<(Fine, string)>(FineErrors.NotFound);
        return Result.Success((fine, (await LabelsAsync(residents, complexId, ct)).GetValueOrDefault(fine.UnitId, "")));
    }

    /// <summary>Aplica una transición: guarda el evento o responde con el error si el estado ya cambió.</summary>
    public static bool Apply(FineEvent? e, IFineRepository repo)
    {
        if (e is null) return false;
        repo.Add(e);
        return true;
    }
}

// ───────────── Vigilante ─────────────

/// <summary>El vigilante propone una multa: queda «Por aprobar», sin valor y sin efecto en la cuenta. Foto opcional.</summary>
public sealed record ProposeFineCommand(Guid? UnitId, string? Offense, string? Description, Stream? Evidence, string? EvidenceExtension)
    : IRequest<Result<FineDetailDto>>;

public sealed class ProposeFineValidator : AbstractValidator<ProposeFineCommand>
{
    public ProposeFineValidator()
    {
        RuleFor(x => x.UnitId).NotNull().WithMessage("Elige la unidad");
        RuleFor(x => x.Offense).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe la falta").OverridePropertyName("offense");
        RuleFor(x => x.Offense).MaximumLength(160).WithMessage("Usa máximo 160 caracteres").OverridePropertyName("offense");
        RuleFor(x => x.Description).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Describe lo ocurrido").OverridePropertyName("description");
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage("Usa máximo 1.000 caracteres").OverridePropertyName("description");
    }
}

public sealed class ProposeFineHandler(
    IFineRepository repo, IGateRepository gate, IIdentityService identity, IStorageService storage, IFineNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ProposeFineCommand, Result<FineDetailDto>>
{
    public async Task<Result<FineDetailDto>> Handle(ProposeFineCommand r, CancellationToken ct)
    {
        if (user.ComplexId is not { } complexId || user.UserId is not { } userId) return Result.Failure<FineDetailDto>(GateErrors.NoComplex);
        var units = (await gate.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);
        if (!units.TryGetValue(r.UnitId!.Value, out var label)) return Result.Failure<FineDetailDto>(FineErrors.UnitNotFound);
        var now = clock.GetUtcNow();
        var evidence = r.Evidence is null ? null : await storage.SaveAsync(r.Evidence, "multas", r.EvidenceExtension ?? "", ct);
        var fine = new Fine
        {
            ComplexId = complexId,
            UnitId = r.UnitId.Value,
            Offense = r.Offense!.Trim(),
            Description = r.Description!.Trim(),
            EvidenceKey = evidence,
            ProposedBy = userId,
            ProposedByName = await FineView.ActorAsync(identity, user, ct),
            CreatedAt = now,
        };
        repo.Add(fine);
        repo.Add(fine.Propose(now));
        await repo.SaveChangesAsync(ct);
        await notifier.ProposedAsync(fine, ct);
        return Result.Success(FineView.Detail(fine, label, now, forAdmin: false));
    }
}

/// <summary>Las multas que propuso el vigilante que pregunta.</summary>
public sealed record ListGateFinesQuery : IRequest<Result<IReadOnlyList<FineRowDto>>>;

public sealed class ListGateFinesHandler(IFineRepository repo, IGateRepository gate, ICurrentUser user)
    : IRequestHandler<ListGateFinesQuery, Result<IReadOnlyList<FineRowDto>>>
{
    public async Task<Result<IReadOnlyList<FineRowDto>>> Handle(ListGateFinesQuery r, CancellationToken ct)
    {
        if (user.ComplexId is not { } complexId || user.UserId is not { } userId) return Result.Failure<IReadOnlyList<FineRowDto>>(GateErrors.NoComplex);
        var units = (await gate.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);
        IReadOnlyList<FineRowDto> rows = (await repo.ProposedByAsync(complexId, userId, ct)).Select(x => FineView.Row(x, units)).ToList();
        return Result.Success(rows);
    }
}

/// <summary>Una multa propuesta por el vigilante (también la que propuso otro del mismo conjunto); sin valor ni historial.</summary>
public sealed record GetGateFineQuery(Guid Id) : IRequest<Result<FineDetailDto>>;

public sealed class GetGateFineHandler(IFineRepository repo, IGateRepository gate, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetGateFineQuery, Result<FineDetailDto>>
{
    public async Task<Result<FineDetailDto>> Handle(GetGateFineQuery r, CancellationToken ct)
    {
        if (user.ComplexId is not { } complexId) return Result.Failure<FineDetailDto>(GateErrors.NoComplex);
        var fine = await repo.GetAsync(r.Id, ct);
        if (fine is null || fine.ComplexId != complexId) return Result.Failure<FineDetailDto>(FineErrors.NotFound);
        var label = (await gate.UnitsAsync(complexId, ct)).FirstOrDefault(u => u.Id == fine.UnitId)?.Label ?? "";
        // Portería nunca ve montos: ni el valor ni el historial; sí el motivo si se rechazó.
        return Result.Success(FineView.Detail(fine, label, clock.GetUtcNow(), forAdmin: false) with { Amount = null });
    }
}

// ───────────── Administradora ─────────────

public sealed record ListFinesQuery(Guid ComplexId, FineStatus? Status, Guid? TowerId, int Page, int PageSize) : IRequest<Result<FineListDto>>;

public sealed class ListFinesHandler(IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListFinesQuery, Result<FineListDto>>
{
    public async Task<Result<FineListDto>> Handle(ListFinesQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<FineListDto>(access.Error!);
        var page = Math.Max(1, r.Page);
        var size = Math.Clamp(r.PageSize, 1, 100);
        IReadOnlyCollection<Guid>? unitIds = r.TowerId is { } t
            ? (await complexes.GetUnitEntitiesAsync(r.ComplexId, ct)).Where(u => u.TowerId == t).Select(u => u.Id).ToList()
            : null;
        var (rows, total) = await repo.ListAsync(r.ComplexId, r.Status, unitIds, r.Status != FineStatus.PendingApproval, page, size, ct);
        var units = await FineView.LabelsAsync(residents, r.ComplexId, ct);
        var pending = await repo.CountAsync(r.ComplexId, FineStatus.PendingApproval, ct);
        return Result.Success(new FineListDto(new PagedResult<FineRowDto>(rows.Select(x => FineView.Row(x, units)).ToList(), page, size, total), pending));
    }
}

public sealed record GetFineQuery(Guid ComplexId, Guid Id) : IRequest<Result<FineDetailDto>>;

public sealed class GetFineHandler(IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetFineQuery, Result<FineDetailDto>>
{
    public async Task<Result<FineDetailDto>> Handle(GetFineQuery r, CancellationToken ct)
    {
        var found = await FineView.OfComplexAsync(repo, residents, complexes, user, r.ComplexId, r.Id, ct);
        return found.IsFailure ? Result.Failure<FineDetailDto>(found.Error!) : Result.Success(FineView.Detail(found.Value.Fine, found.Value.Unit, clock.GetUtcNow(), forAdmin: true));
    }
}

/// <summary>Aprobar con el valor en pesos (mayor que cero), rechazar con motivo o anular con motivo.</summary>
public enum FineDecision
{
    Approve,
    Reject,
    Annul,
}

public sealed record DecideFineCommand(Guid ComplexId, Guid Id, FineDecision Decision, decimal? Amount, string? Reason) : IRequest<Result>;

public sealed class DecideFineValidator : AbstractValidator<DecideFineCommand>
{
    public DecideFineValidator()
    {
        RuleFor(x => x.Amount).Must(a => a > 0).When(x => x.Decision == FineDecision.Approve).WithMessage("Escribe un valor mayor que cero").OverridePropertyName("amount");
        RuleFor(x => x.Reason).Must(t => !string.IsNullOrWhiteSpace(t)).When(x => x.Decision != FineDecision.Approve)
            .WithMessage("Escribe el motivo").OverridePropertyName("reason");
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage("Usa máximo 500 caracteres").OverridePropertyName("reason");
    }
}

public sealed class DecideFineHandler(
    IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, IIdentityService identity, IFineNotifier notifier,
    ICurrentUser user, TimeProvider clock) : IRequestHandler<DecideFineCommand, Result>
{
    public async Task<Result> Handle(DecideFineCommand r, CancellationToken ct)
    {
        var found = await FineView.OfComplexAsync(repo, residents, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        var fine = found.Value.Fine;
        var now = clock.GetUtcNow();
        var by = await FineView.ActorAsync(identity, user, ct);
        if (r.Decision == FineDecision.Annul && fine.Status == FineStatus.Charged) return Result.Failure(FineErrors.AlreadyCharged);
        var done = r.Decision switch
        {
            FineDecision.Approve => FineView.Apply(fine.Approve(r.Amount!.Value, by, now), repo),
            FineDecision.Reject => FineView.Apply(fine.Reject(r.Reason!, by, now), repo),
            _ => FineView.Apply(fine.Annul(r.Reason!, by, now), repo),
        };
        if (!done) return Result.Failure(r.Decision == FineDecision.Annul ? FineErrors.CannotAnnul : FineErrors.AlreadyDecided);
        // Dos decisiones a la vez: la segunda choca con xmin y el repositorio responde 409.
        await repo.SaveChangesAsync(ct);
        if (r.Decision == FineDecision.Approve) await notifier.ApprovedAsync(fine, ct);
        else if (r.Decision == FineDecision.Annul) await notifier.AnnulledAsync(fine, ct);
        return Result.Success();
    }
}

/// <summary>Apelaciones por resolver, de la más antigua a la más reciente.</summary>
public sealed record ListAppealsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<FineRowDto>>>;

public sealed class ListAppealsHandler(IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListAppealsQuery, Result<IReadOnlyList<FineRowDto>>>
{
    public async Task<Result<IReadOnlyList<FineRowDto>>> Handle(ListAppealsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<FineRowDto>>(access.Error!);
        var units = await FineView.LabelsAsync(residents, r.ComplexId, ct);
        IReadOnlyList<FineRowDto> rows = (await repo.AppealsAsync(r.ComplexId, ct)).Select(x => FineView.Row(x, units)).ToList();
        return Result.Success(rows);
    }
}

/// <summary>Aceptar la apelación deja la multa «Sin efecto»; rechazarla la deja «Firme». El motivo es obligatorio en ambos casos.</summary>
public sealed record ResolveAppealCommand(Guid ComplexId, Guid Id, bool Accept, string? Reason) : IRequest<Result>;

public sealed class ResolveAppealValidator : AbstractValidator<ResolveAppealCommand>
{
    public ResolveAppealValidator()
    {
        RuleFor(x => x.Reason).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el motivo").OverridePropertyName("reason");
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage("Usa máximo 500 caracteres").OverridePropertyName("reason");
    }
}

public sealed class ResolveAppealHandler(
    IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, IIdentityService identity, IFineNotifier notifier,
    ICurrentUser user, TimeProvider clock) : IRequestHandler<ResolveAppealCommand, Result>
{
    public async Task<Result> Handle(ResolveAppealCommand r, CancellationToken ct)
    {
        var found = await FineView.OfComplexAsync(repo, residents, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        var fine = found.Value.Fine;
        var by = await FineView.ActorAsync(identity, user, ct);
        if (!FineView.Apply(fine.ResolveAppeal(r.Accept, r.Reason!, by, clock.GetUtcNow()), repo)) return Result.Failure(FineErrors.AppealResolved);
        await repo.SaveChangesAsync(ct);
        await notifier.AppealResolvedAsync(fine, r.Accept, ct);
        return Result.Success();
    }
}

/// <summary>Deshace la última decisión, dentro del primer minuto. El aviso que ya recibió el residente no se retira (*Supuesto*).</summary>
public sealed record UndoFineDecisionCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class UndoFineDecisionHandler(
    IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UndoFineDecisionCommand, Result>
{
    public async Task<Result> Handle(UndoFineDecisionCommand r, CancellationToken ct)
    {
        var found = await FineView.OfComplexAsync(repo, residents, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure(found.Error!);
        var by = await FineView.ActorAsync(identity, user, ct);
        if (!FineView.Apply(found.Value.Fine.Undo(by, clock.GetUtcNow()), repo)) return Result.Failure(FineErrors.CannotUndo);
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Evidencia del vigilante o soporte de la apelación, solo para la administración.</summary>
public sealed record GetFineFileQuery(Guid ComplexId, Guid Id, bool Appeal) : IRequest<Result<ReceiptFile>>;

public sealed class GetFineFileHandler(
    IFineRepository repo, IResidentRepository residents, IResidentialRepository complexes, IStorageService storage, ICurrentUser user)
    : IRequestHandler<GetFineFileQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetFineFileQuery r, CancellationToken ct)
    {
        var found = await FineView.OfComplexAsync(repo, residents, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<ReceiptFile>(found.Error!);
        var key = r.Appeal ? found.Value.Fine.AppealFileKey : found.Value.Fine.EvidenceKey;
        if (key is null) return Result.Failure<ReceiptFile>(FineErrors.FileMissing);
        var stream = await storage.OpenAsync(key, ct);
        return stream is null
            ? Result.Failure<ReceiptFile>(FineErrors.FileMissing)
            : Result.Success(new ReceiptFile(stream, Path.GetExtension(key).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".heic" => "image/heic",
                _ => "image/jpeg",
            }, Path.GetFileName(key)));
    }
}

// ───────────── Residente ─────────────

/// <summary>«Mis multas»: las de la unidad, sin las «Por aprobar» ni las «Rechazadas».</summary>
public sealed record ListMyFinesQuery : IRequest<Result<IReadOnlyList<FineRowDto>>>;

public sealed class ListMyFinesHandler(IFineRepository repo, IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<ListMyFinesQuery, Result<IReadOnlyList<FineRowDto>>>
{
    public async Task<Result<IReadOnlyList<FineRowDto>>> Handle(ListMyFinesQuery r, CancellationToken ct)
    {
        var mine = await MyUnits.OfAsync(residents, user, ct);
        var units = new Dictionary<Guid, string>();
        foreach (var c in mine.Select(m => m.ComplexId).Distinct())
            foreach (var (id, label) in await FineView.LabelsAsync(residents, c, ct)) units[id] = label;
        var rows = await repo.VisibleToResidentAsync(mine.Select(m => m.UnitId).Distinct().ToList(), ct);
        IReadOnlyList<FineRowDto> list = rows.Select(x => FineView.Row(x, units) with { ProposedBy = "", HasEvidence = false }).ToList();
        return Result.Success(list);
    }
}

public sealed record GetMyFineQuery(Guid Id) : IRequest<Result<FineDetailDto>>;

public sealed class GetMyFineHandler(IFineRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyFineQuery, Result<FineDetailDto>>
{
    public async Task<Result<FineDetailDto>> Handle(GetMyFineQuery r, CancellationToken ct)
    {
        var mine = await MyUnits.OfAsync(residents, user, ct);
        var fine = await repo.GetAsync(r.Id, ct);
        var me = fine is null ? null : mine.FirstOrDefault(m => m.UnitId == fine.UnitId);
        if (fine is null || me is null || fine.Status is FineStatus.PendingApproval or FineStatus.Rejected) return Result.Failure<FineDetailDto>(FineErrors.NotFound);
        var label = (await FineView.LabelsAsync(residents, me.ComplexId, ct)).GetValueOrDefault(fine.UnitId, "");
        // El residente no ve quién propuso ni la evidencia del vigilante.
        return Result.Success(FineView.Detail(fine, label, clock.GetUtcNow(), forAdmin: false) with { ProposedBy = "", HasEvidence = false });
    }
}

/// <summary>Apelar una vez, con motivo, dentro del plazo y mientras esté «Aprobada». Soporte opcional (PDF, JPG o PNG).</summary>
public sealed record AppealFineCommand(Guid Id, string? Reason, Stream? File, string? FileExtension) : IRequest<Result>;

public sealed class AppealFineValidator : AbstractValidator<AppealFineCommand>
{
    public AppealFineValidator()
    {
        RuleFor(x => x.Reason).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el motivo de la apelación").OverridePropertyName("reason");
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage("Usa máximo 500 caracteres").OverridePropertyName("reason");
    }
}

public sealed class AppealFineHandler(
    IFineRepository repo, IResidentRepository residents, IIdentityService identity, IStorageService storage, IFineNotifier notifier,
    ICurrentUser user, TimeProvider clock) : IRequestHandler<AppealFineCommand, Result>
{
    public async Task<Result> Handle(AppealFineCommand r, CancellationToken ct)
    {
        var mine = await MyUnits.OfAsync(residents, user, ct);
        var fine = await repo.GetAsync(r.Id, ct);
        if (fine is null || mine.All(m => m.UnitId != fine.UnitId) || fine.Status is FineStatus.PendingApproval or FineStatus.Rejected)
            return Result.Failure(FineErrors.NotFound);
        var now = clock.GetUtcNow();
        if (fine.AppealedAt is not null) return Result.Failure(FineErrors.AlreadyAppealed);
        if (fine.Status != FineStatus.Approved)
            return Result.Failure(fine.Status == FineStatus.Final ? FineErrors.AppealExpired : FineErrors.NotAppealable);
        if (FineRules.AppealExpired(fine, now)) return Result.Failure(FineErrors.AppealExpired);
        var key = r.File is null ? null : await storage.SaveAsync(r.File, "multas-apelaciones", r.FileExtension ?? "", ct);
        var by = await FineView.ActorAsync(identity, user, ct);
        if (!FineView.Apply(fine.Appeal(r.Reason!, key, by, now), repo))
        {
            if (key is not null) await storage.DeleteAsync(key, ct);
            return Result.Failure(FineErrors.NotAppealable);
        }
        await repo.SaveChangesAsync(ct);
        await notifier.AppealedAsync(fine, ct);
        return Result.Success();
    }
}

// ───────────── Plazo y cobro ─────────────

/// <summary>
/// Pasa a «Firme» las aprobadas con el plazo vencido y sin apelación, sin intervención de una persona. Idempotente: una
/// multa en apelación, o ya firme, no cambia. Cambia el estado y escribe su evento, con un solo <c>SaveChanges</c>.
/// </summary>
public sealed record FirmFinesCommand(Guid? ComplexId = null) : IRequest<int>;

public sealed class FirmFinesHandler(IFineRepository repo, TimeProvider clock) : IRequestHandler<FirmFinesCommand, int>
{
    public async Task<int> Handle(FirmFinesCommand r, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var firmed = 0;
        foreach (var fine in await repo.ApprovedAsync(r.ComplexId, ct))
            if (FineView.Apply(fine.Firm(now), repo)) firmed++;
        if (firmed > 0) await repo.SaveChangesAsync(ct);
        return firmed;
    }
}

/// <summary>Las multas que entran en la cuota de cada unidad al generarla (o verla en la vista previa).</summary>
public static class FineBilling
{
    /// <summary>
    /// Multas «Firmes» sin cuota, por unidad. Si <paramref name="settle"/>, las aprobadas con plazo vencido pasan antes a «Firme»
    /// (con su evento) para no depender de que el trabajador haya corrido; la vista previa solo las cuenta.
    /// </summary>
    public static async Task<ILookup<Guid, Fine>> ForComplexAsync(IFineRepository repo, Guid complexId, DateTimeOffset now, bool settle, CancellationToken ct)
    {
        var chargeable = (await repo.UnbilledFinalAsync(complexId, ct)).ToList();
        foreach (var fine in await repo.ApprovedAsync(complexId, ct))
        {
            if (!FineRules.AppealExpired(fine, now)) continue;
            if (settle) FineView.Apply(fine.Firm(now), repo);
            chargeable.Add(fine);
        }
        return chargeable.ToLookup(f => f.UnitId);
    }

    /// <summary>Anular el borrador: las multas que tenía vuelven a «Firme» sin cuota.</summary>
    public static async Task ReleaseAsync(IFineRepository repo, IEnumerable<Guid> feeIds, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var fine in await repo.OfFeesAsync(feeIds, ct)) FineView.Apply(fine.Release(now), repo);
    }

    /// <summary>La línea «Multas» de las cuotas con multas: nombre y valor de cada una.</summary>
    public static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<FineItemDto>>> ItemsForFeesAsync(IFineRepository repo, IEnumerable<Guid> feeIds, CancellationToken ct) =>
        (await repo.OfFeesAsync(feeIds, ct)).Where(f => f.FeeId is not null)
            .GroupBy(f => f.FeeId!.Value)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FineItemDto>)g.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id).Select(f => new FineItemDto(f.Offense, f.Amount ?? 0)).ToList());

    public static async Task<AccountDto> AttachAsync(IFineRepository repo, AccountDto account, CancellationToken ct)
    {
        var withFines = account.Fees.Where(f => f.Fine > 0).Select(f => f.Id).ToList();
        if (withFines.Count == 0) return account;
        var items = await ItemsForFeesAsync(repo, withFines, ct);
        return account with { Fees = account.Fees.Select(f => items.TryGetValue(f.Id, out var i) ? f with { FineItems = i } : f).ToList() };
    }
}
