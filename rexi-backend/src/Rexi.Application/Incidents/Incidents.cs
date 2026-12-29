using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Gate;
using Rexi.Application.Finance;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Incidents;
using Rexi.Domain.Visitors;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Incidents;

// Reporte de novedades (openspec/changes/reportes-novedades-ia; *Supuesto* hasta que el CEO apruebe el alcance).

internal static class IncidentView
{
    public static async Task<string> ActorAsync(IIdentityService identity, ICurrentUser user, CancellationToken ct) =>
        user.UserId is { } id ? (await identity.FindByIdAsync(id, ct))?.FullName ?? "" : "";

    public static IncidentRowDto Row(Incident i) =>
        new(i.Id, i.Code, i.Location, i.Description, i.Status, i.Category, i.Priority, i.PrioritySource, i.Explanation, i.ReportedByName, i.ReportedFrom,
            i.PhotoKey is not null, i.CreatedAt, i.UpdatedAt);

    public static async Task<IncidentDetailDto> DetailAsync(IIncidentRepository repo, Incident i, CancellationToken ct)
    {
        var l = await repo.GetAsync(i.Id, ct) ?? i;
        return new IncidentDetailDto(Row(l), l.SuggestedCategory, l.SuggestedPriority, l.PriorityChangedBy,
            l.Events.OrderBy(e => e.At).Select(e => new IncidentEventDto(e.At, e.Kind, e.By, e.Detail)).ToList());
    }

    public static async Task<Result<Incident>> OfComplexAsync(IIncidentRepository repo, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<Incident>(access.Error!);
        var i = await repo.GetAsync(id, ct);
        return i is null || i.ComplexId != complexId ? Result.Failure<Incident>(IncidentErrors.NotFound) : Result.Success(i);
    }

    /// <summary>Crea la novedad y la clasifica. Que falle la clasificación no bloquea el reporte (<see cref="IncidentTriage"/>).</summary>
    public static async Task<Incident> NewAsync(
        IIncidentRepository repo, IStorageService storage, IncidentTriage triage, Guid complexId, string location, string description,
        Stream? photo, string? ext, Guid? userId, string by, ReporterKind from, DateTimeOffset now, CancellationToken ct)
    {
        var key = photo is null ? null : await storage.SaveAsync(photo, "novedades", ext ?? "", ct);
        var incident = new Incident
        {
            ComplexId = complexId, Number = await repo.NextNumberAsync(complexId, ct), Location = location.Trim(), Description = description.Trim(),
            PhotoKey = key, ReportedByUserId = userId, ReportedByName = by, ReportedFrom = from, CreatedAt = now, UpdatedAt = now, CreatedBy = userId,
        };
        await triage.ClassifyAsync(incident, ct);
        repo.Add(incident);
        repo.Add(incident.Reported(by, now));
        return incident;
    }

    public static ReceiptFile? Photo(Stream? stream, string key) =>
        stream is null ? null : new ReceiptFile(stream, Path.GetExtension(key).ToLowerInvariant() switch { ".png" => "image/png", ".webp" => "image/webp", ".heic" => "image/heic", _ => "image/jpeg" }, Path.GetFileName(key));

    public static MyIncidentDto Mine(Incident i) =>
        new(i.Id, i.Code, i.Location, i.Description, i.Status,
            i.Events.OrderByDescending(e => e.At).FirstOrDefault(e => e.Kind is IncidentEventKind.Note or IncidentEventKind.Attended or IncidentEventKind.Discarded && !string.IsNullOrWhiteSpace(e.Detail))?.Detail,
            i.CreatedAt);
}

public interface IIncidentInput
{
    string? Location { get; }
    string? Description { get; }
}

public class IncidentInputValidator<T> : AbstractValidator<T> where T : IIncidentInput
{
    public IncidentInputValidator()
    {
        RuleFor(x => x.Location).Must(a => !string.IsNullOrWhiteSpace(a)).WithMessage("Escribe dónde pasó").OverridePropertyName("location");
        RuleFor(x => x.Location).MaximumLength(100).WithMessage("Usa máximo 100 caracteres").OverridePropertyName("location");
        RuleFor(x => x.Description).Must(d => d is not null && d.Trim().Length >= 10).WithMessage("Cuenta qué pasó con al menos 10 caracteres").OverridePropertyName("description");
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage("Usa máximo 1000 caracteres").OverridePropertyName("description");
    }
}

// ───────────── Reportar ─────────────

/// <summary>El residente reporta una novedad. Si está en más de un conjunto, dice cuál.</summary>
public sealed record ReportMyIncidentCommand(Guid? ComplexId, string? Location, string? Description, Stream? Photo, string? PhotoExtension)
    : IRequest<Result<MyIncidentDto>>, IIncidentInput;

public sealed class ReportMyIncidentValidator : IncidentInputValidator<ReportMyIncidentCommand>;

public sealed class ReportMyIncidentHandler(
    IIncidentRepository repo, IResidentRepository residents, IIdentityService identity, IStorageService storage, IncidentTriage triage, IIncidentNotifier notifier,
    ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts) : IRequestHandler<ReportMyIncidentCommand, Result<MyIncidentDto>>
{
    public async Task<Result<MyIncidentDto>> Handle(ReportMyIncidentCommand r, CancellationToken ct)
    {
        var complexIds = (await MyUnits.OfAsync(residents, user, ct)).Select(m => m.ComplexId).Distinct().ToList();
        if (complexIds.Count == 0) return Result.Failure<MyIncidentDto>(IncidentErrors.NoComplex);
        Guid complexId;
        if (r.ComplexId is { } chosen)
        {
            if (!complexIds.Contains(chosen)) return Result.Failure<MyIncidentDto>(IncidentErrors.NoComplex);
            complexId = chosen;
        }
        else if (complexIds.Count == 1) complexId = complexIds[0];
        else throw new ValidationException(new Dictionary<string, string[]> { ["complexId"] = ["Elige el conjunto"] });
        var incident = await IncidentView.NewAsync(
            repo, storage, triage, complexId, r.Location!, r.Description!, r.Photo, r.PhotoExtension, user.UserId,
            await IncidentView.ActorAsync(identity, user, ct), ReporterKind.Resident, clock.GetUtcNow(), ct);
        await repo.SaveChangesAsync(ct);
        if (incident.Priority == IncidentPriority.Urgent)
        {
            await notifier.UrgentAsync(incident, ct);
            await alerts.ChangedAsync(complexId, ct);
        }
        return Result.Success(IncidentView.Mine(await repo.GetAsync(incident.Id, ct) ?? incident));
    }
}

/// <summary>Portería reporta durante su turno: queda registrado quién lo reportó.</summary>
public sealed record ReportGateIncidentCommand(string? Location, string? Description, Stream? Photo, string? PhotoExtension)
    : IRequest<Result<MyIncidentDto>>, IIncidentInput;

public sealed class ReportGateIncidentValidator : IncidentInputValidator<ReportGateIncidentCommand>;

public sealed class ReportGateIncidentHandler(
    IIncidentRepository repo, IIdentityService identity, IStorageService storage, IncidentTriage triage, IIncidentNotifier notifier,
    ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts) : IRequestHandler<ReportGateIncidentCommand, Result<MyIncidentDto>>
{
    public async Task<Result<MyIncidentDto>> Handle(ReportGateIncidentCommand r, CancellationToken ct)
    {
        if (user.ComplexId is not { } complexId) return Result.Failure<MyIncidentDto>(IncidentErrors.NoComplex);
        var incident = await IncidentView.NewAsync(
            repo, storage, triage, complexId, r.Location!, r.Description!, r.Photo, r.PhotoExtension, user.UserId,
            await IncidentView.ActorAsync(identity, user, ct), ReporterKind.Gate, clock.GetUtcNow(), ct);
        await repo.SaveChangesAsync(ct);
        if (incident.Priority == IncidentPriority.Urgent)
        {
            await notifier.UrgentAsync(incident, ct);
            await alerts.ChangedAsync(complexId, ct);
        }
        return Result.Success(IncidentView.Mine(await repo.GetAsync(incident.Id, ct) ?? incident));
    }
}

public sealed record ListMyIncidentsQuery : IRequest<Result<IReadOnlyList<MyIncidentDto>>>;

/// <summary>Solo lo que reportó quien pregunta: nunca lo de otras personas.</summary>
public sealed class ListMyIncidentsHandler(IIncidentRepository repo, ICurrentUser user) : IRequestHandler<ListMyIncidentsQuery, Result<IReadOnlyList<MyIncidentDto>>>
{
    public async Task<Result<IReadOnlyList<MyIncidentDto>>> Handle(ListMyIncidentsQuery r, CancellationToken ct) =>
        Result.Success<IReadOnlyList<MyIncidentDto>>(user.UserId is { } uid ? (await repo.ListOfUserAsync(uid, ct)).Select(IncidentView.Mine).ToList() : []);
}

// ───────────── Administradora ─────────────

public sealed record ListIncidentsQuery(Guid ComplexId, IncidentStatus? Status, int Page, int PageSize) : IRequest<Result<IncidentPageDto>>;

public sealed class ListIncidentsValidator : AbstractValidator<ListIncidentsQuery>
{
    public ListIncidentsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o más").OverridePropertyName("page");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("Pide entre 1 y 100 por página").OverridePropertyName("pageSize");
    }
}

public sealed class ListIncidentsHandler(IIncidentRepository repo, IResidentialRepository complexes, ICurrentUser user) : IRequestHandler<ListIncidentsQuery, Result<IncidentPageDto>>
{
    public async Task<Result<IncidentPageDto>> Handle(ListIncidentsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IncidentPageDto>(access.Error!);
        var (rows, total) = await repo.ListAsync(r.ComplexId, r.Status, r.Page, r.PageSize, ct);
        return Result.Success(new IncidentPageDto(rows.Select(IncidentView.Row).ToList(), total, r.Page, r.PageSize));
    }
}

public sealed record GetIncidentQuery(Guid ComplexId, Guid Id) : IRequest<Result<IncidentDetailDto>>;

public sealed class GetIncidentHandler(IIncidentRepository repo, IResidentialRepository complexes, ICurrentUser user) : IRequestHandler<GetIncidentQuery, Result<IncidentDetailDto>>
{
    public async Task<Result<IncidentDetailDto>> Handle(GetIncidentQuery r, CancellationToken ct)
    {
        var i = await IncidentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        return i.IsFailure ? Result.Failure<IncidentDetailDto>(i.Error!) : Result.Success(await IncidentView.DetailAsync(repo, i.Value!, ct));
    }
}

/// <summary>Pasa a «en revisión», «atendida» o «descartada»; la nota la ve quien reportó cuando se atiende.</summary>
public sealed record ChangeIncidentStatusCommand(Guid ComplexId, Guid Id, IncidentStatus Target, string? Note) : IRequest<Result<IncidentDetailDto>>;

public sealed class ChangeIncidentStatusValidator : AbstractValidator<ChangeIncidentStatusCommand>
{
    public ChangeIncidentStatusValidator()
    {
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("note");
    }
}

public sealed class ChangeIncidentStatusHandler(
    IIncidentRepository repo, IResidentialRepository complexes, IIdentityService identity, IIncidentNotifier notifier, ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts)
    : IRequestHandler<ChangeIncidentStatusCommand, Result<IncidentDetailDto>>
{
    public async Task<Result<IncidentDetailDto>> Handle(ChangeIncidentStatusCommand r, CancellationToken ct)
    {
        var found = await IncidentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<IncidentDetailDto>(found.Error!);
        var i = found.Value!;
        var from = i.Status;
        var by = await IncidentView.ActorAsync(identity, user, ct);
        var now = clock.GetUtcNow();
        var e = r.Target switch
        {
            IncidentStatus.InReview => i.Review(r.Note, by, now),
            IncidentStatus.Attended => i.Attend(r.Note, by, now),
            IncidentStatus.Discarded => i.Discard(r.Note, by, now),
            _ => null,
        };
        if (e is null) return Result.Failure<IncidentDetailDto>(IncidentErrors.Transition(from, IncidentErrors.Label(r.Target)));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        if (r.Target == IncidentStatus.Attended) await notifier.AttendedAsync(i, e.Detail, ct);
        if (i.Priority == IncidentPriority.Urgent) await alerts.ChangedAsync(i.ComplexId, ct);
        return Result.Success(await IncidentView.DetailAsync(repo, i, ct));
    }
}

/// <summary>Deshace el último cambio de estado, dentro del primer minuto. El aviso que ya recibió quien reportó no se retira (*Supuesto*).</summary>
public sealed record UndoIncidentStatusCommand(Guid ComplexId, Guid Id) : IRequest<Result<IncidentDetailDto>>;

public sealed class UndoIncidentStatusHandler(
    IIncidentRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts)
    : IRequestHandler<UndoIncidentStatusCommand, Result<IncidentDetailDto>>
{
    public async Task<Result<IncidentDetailDto>> Handle(UndoIncidentStatusCommand r, CancellationToken ct)
    {
        var found = await IncidentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<IncidentDetailDto>(found.Error!);
        var i = found.Value!;
        if (i.Undo(await IncidentView.ActorAsync(identity, user, ct), clock.GetUtcNow()) is not { } e) return Result.Failure<IncidentDetailDto>(IncidentErrors.CannotUndo);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        if (i.Priority == IncidentPriority.Urgent) await alerts.ChangedAsync(i.ComplexId, ct);
        return Result.Success(await IncidentView.DetailAsync(repo, i, ct));
    }
}

/// <summary>La administración corrige la prioridad (y la categoría): queda quién la cambió y la sugerencia original.</summary>
public sealed record ChangeIncidentPriorityCommand(Guid ComplexId, Guid Id, IncidentPriority? Priority, IncidentCategory? Category) : IRequest<Result<IncidentDetailDto>>;

public sealed class ChangeIncidentPriorityValidator : AbstractValidator<ChangeIncidentPriorityCommand>
{
    public ChangeIncidentPriorityValidator()
    {
        RuleFor(x => x.Priority).Must(p => p is not null && p != IncidentPriority.Unclassified).WithMessage("Elige la prioridad").OverridePropertyName("priority");
    }
}

public sealed class ChangeIncidentPriorityHandler(
    IIncidentRepository repo, IResidentialRepository complexes, IIdentityService identity, IIncidentNotifier notifier, ICurrentUser user, TimeProvider clock, IGateAlertSignal alerts)
    : IRequestHandler<ChangeIncidentPriorityCommand, Result<IncidentDetailDto>>
{
    public async Task<Result<IncidentDetailDto>> Handle(ChangeIncidentPriorityCommand r, CancellationToken ct)
    {
        var found = await IncidentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<IncidentDetailDto>(found.Error!);
        var i = found.Value!;
        var before = i.Priority;
        var e = i.ChangePriority(r.Priority!.Value, r.Category, await IncidentView.ActorAsync(identity, user, ct), clock.GetUtcNow());
        if (e is null) return Result.Failure<IncidentDetailDto>(IncidentErrors.Transition(i.Status, "otra prioridad"));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        if (i.Priority == IncidentPriority.Urgent && before != IncidentPriority.Urgent) await notifier.UrgentAsync(i, ct);
        if ((i.Priority == IncidentPriority.Urgent) != (before == IncidentPriority.Urgent)) await alerts.ChangedAsync(i.ComplexId, ct);
        return Result.Success(await IncidentView.DetailAsync(repo, i, ct));
    }
}

public sealed record AddIncidentNoteCommand(Guid ComplexId, Guid Id, string? Note) : IRequest<Result<IncidentDetailDto>>;

public sealed class AddIncidentNoteValidator : AbstractValidator<AddIncidentNoteCommand>
{
    public AddIncidentNoteValidator()
    {
        RuleFor(x => x.Note).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Escribe la nota").OverridePropertyName("note");
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("note");
    }
}

public sealed class AddIncidentNoteHandler(IIncidentRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AddIncidentNoteCommand, Result<IncidentDetailDto>>
{
    public async Task<Result<IncidentDetailDto>> Handle(AddIncidentNoteCommand r, CancellationToken ct)
    {
        var found = await IncidentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<IncidentDetailDto>(found.Error!);
        var i = found.Value!;
        var e = i.AddNote(r.Note!, await IncidentView.ActorAsync(identity, user, ct), clock.GetUtcNow());
        if (e is null) return Result.Failure<IncidentDetailDto>(IncidentErrors.Transition(i.Status, "Nota"));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(await IncidentView.DetailAsync(repo, i, ct));
    }
}

public sealed record GetIncidentPhotoQuery(Guid ComplexId, Guid Id) : IRequest<Result<ReceiptFile>>;

public sealed class GetIncidentPhotoHandler(IIncidentRepository repo, IResidentialRepository complexes, IStorageService storage, ICurrentUser user)
    : IRequestHandler<GetIncidentPhotoQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetIncidentPhotoQuery r, CancellationToken ct)
    {
        var found = await IncidentView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<ReceiptFile>(found.Error!);
        var key = found.Value!.PhotoKey;
        if (key is null) return Result.Failure<ReceiptFile>(IncidentErrors.PhotoMissing);
        return IncidentView.Photo(await storage.OpenAsync(key, ct), key) is { } file ? Result.Success(file) : Result.Failure<ReceiptFile>(IncidentErrors.PhotoMissing);
    }
}
