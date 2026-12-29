using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Maintenance;
using Rexi.Domain.Visitors;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Maintenance;

// Tickets de mantenimiento (openspec/changes/tickets-mantenimiento; *Supuesto* hasta que el CEO apruebe el alcance).

internal static class MaintenanceView
{
    public static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });

    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(Colombia.Local(clock.GetUtcNow()).DateTime);

    public static async Task<string> ActorAsync(IIdentityService identity, ICurrentUser user, CancellationToken ct) =>
        user.UserId is { } id ? (await identity.FindByIdAsync(id, ct))?.FullName ?? "" : "";

    public static TicketRowDto Row(Ticket t, IReadOnlyDictionary<Guid, string> providers) =>
        new(t.Id, t.Code, t.Area, t.Description, t.Status, t.ProviderId is { } p ? providers.GetValueOrDefault(p) : null, t.RequestedByName,
            t.PreventiveTaskId is not null, t.PhotoKey is not null, t.CreatedAt, t.UpdatedAt);

    public static async Task<Dictionary<Guid, string>> ProviderNamesAsync(IMaintenanceRepository repo, Guid complexId, CancellationToken ct) =>
        (await repo.ProvidersAsync(complexId, ct)).ToDictionary(p => p.Id, p => p.Name);

    public static async Task<TicketDetailDto> DetailAsync(IMaintenanceRepository repo, Ticket t, CancellationToken ct)
    {
        var loaded = await repo.GetAsync(t.Id, ct) ?? t;
        return new TicketDetailDto(
            Row(loaded, await ProviderNamesAsync(repo, loaded.ComplexId, ct)), loaded.ReopenedCount,
            loaded.Events.OrderBy(e => e.At).Select(e => new TicketEventDto(e.At, e.Kind, e.By, e.Detail)).ToList());
    }

    public static async Task<Result<Ticket>> OfComplexAsync(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user, Guid complexId, Guid id, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
        if (access.IsFailure) return Result.Failure<Ticket>(access.Error!);
        var t = await repo.GetAsync(id, ct);
        return t is null || t.ComplexId != complexId ? Result.Failure<Ticket>(MaintenanceErrors.TicketNotFound) : Result.Success(t);
    }

    public static async Task<Ticket> NewAsync(
        IMaintenanceRepository repo, IStorageService storage, Guid complexId, string area, string description, Stream? photo, string? ext,
        Guid? userId, string by, DateTimeOffset now, CancellationToken ct)
    {
        var key = photo is null ? null : await storage.SaveAsync(photo, "mantenimiento", ext ?? "", ct);
        var ticket = new Ticket
        {
            ComplexId = complexId, Number = await repo.NextNumberAsync(complexId, ct), Area = area.Trim(), Description = description.Trim(),
            PhotoKey = key, RequestedByUserId = userId, RequestedByName = by, CreatedAt = now, UpdatedAt = now, CreatedBy = userId,
        };
        repo.Add(ticket);
        repo.Add(ticket.Created(by, now));
        return ticket;
    }

    public static ReceiptFile? Photo(Stream? stream, string key) =>
        stream is null ? null : new ReceiptFile(stream, Path.GetExtension(key).ToLowerInvariant() switch { ".png" => "image/png", ".webp" => "image/webp", ".heic" => "image/heic", _ => "image/jpeg" }, Path.GetFileName(key));
}

public class TicketInputValidator<T> : AbstractValidator<T> where T : ITicketInput
{
    public TicketInputValidator()
    {
        RuleFor(x => x.Area).Must(a => !string.IsNullOrWhiteSpace(a)).WithMessage("Elige o escribe la zona común").OverridePropertyName("area");
        RuleFor(x => x.Area).MaximumLength(100).WithMessage("Usa máximo 100 caracteres").OverridePropertyName("area");
        RuleFor(x => x.Description).Must(d => d is not null && d.Trim().Length >= 10).WithMessage("Describe el problema con al menos 10 caracteres").OverridePropertyName("description");
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage("Usa máximo 1000 caracteres").OverridePropertyName("description");
    }
}

public interface ITicketInput
{
    string? Area { get; }
    string? Description { get; }
}

// ───────────── Administradora ─────────────

/// <summary>La administradora crea una solicitud en nombre propio (por ejemplo una que vio en la ronda).</summary>
public sealed record CreateTicketCommand(Guid ComplexId, string? Area, string? Description, Stream? Photo, string? PhotoExtension)
    : IRequest<Result<TicketDetailDto>>, ITicketInput;

public sealed class CreateTicketValidator : TicketInputValidator<CreateTicketCommand>;

public sealed class CreateTicketHandler(
    IMaintenanceRepository repo, IResidentialRepository complexes, IIdentityService identity, IStorageService storage, IMaintenanceNotifier notifier,
    ICurrentUser user, TimeProvider clock) : IRequestHandler<CreateTicketCommand, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> Handle(CreateTicketCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<TicketDetailDto>(access.Error!);
        var ticket = await MaintenanceView.NewAsync(
            repo, storage, r.ComplexId, r.Area!, r.Description!, r.Photo, r.PhotoExtension, user.UserId, await MaintenanceView.ActorAsync(identity, user, ct), clock.GetUtcNow(), ct);
        await repo.SaveChangesAsync(ct);
        await notifier.CreatedAsync(ticket, ct);
        return Result.Success(await MaintenanceView.DetailAsync(repo, ticket, ct));
    }
}

public sealed record ListTicketsQuery(Guid ComplexId, TicketStatus? Status, string? Area, Guid? ProviderId, int Page, int PageSize) : IRequest<Result<TicketPageDto>>;

public sealed class ListTicketsValidator : AbstractValidator<ListTicketsQuery>
{
    public ListTicketsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o más").OverridePropertyName("page");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("Pide entre 1 y 100 por página").OverridePropertyName("pageSize");
    }
}

public sealed class ListTicketsHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListTicketsQuery, Result<TicketPageDto>>
{
    public async Task<Result<TicketPageDto>> Handle(ListTicketsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<TicketPageDto>(access.Error!);
        var (rows, total) = await repo.ListAsync(r.ComplexId, r.Status, r.Area, r.ProviderId, r.Page, r.PageSize, ct);
        var providers = await MaintenanceView.ProviderNamesAsync(repo, r.ComplexId, ct);
        return Result.Success(new TicketPageDto(rows.Select(t => MaintenanceView.Row(t, providers)).ToList(), total, r.Page, r.PageSize));
    }
}

public sealed record ListAreasQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<AreaCount>>>;

public sealed class ListAreasHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<ListAreasQuery, Result<IReadOnlyList<AreaCount>>>
{
    public async Task<Result<IReadOnlyList<AreaCount>>> Handle(ListAreasQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        return access.IsFailure ? Result.Failure<IReadOnlyList<AreaCount>>(access.Error!) : Result.Success(await repo.AreasAsync(r.ComplexId, ct));
    }
}

public sealed record GetTicketQuery(Guid ComplexId, Guid Id) : IRequest<Result<TicketDetailDto>>;

public sealed class GetTicketHandler(IMaintenanceRepository repo, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<GetTicketQuery, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> Handle(GetTicketQuery r, CancellationToken ct)
    {
        var t = await MaintenanceView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        return t.IsFailure ? Result.Failure<TicketDetailDto>(t.Error!) : Result.Success(await MaintenanceView.DetailAsync(repo, t.Value!, ct));
    }
}

public sealed record AssignTicketCommand(Guid ComplexId, Guid Id, Guid? ProviderId, string? Note) : IRequest<Result<TicketDetailDto>>;

public sealed class AssignTicketValidator : AbstractValidator<AssignTicketCommand>
{
    public AssignTicketValidator()
    {
        RuleFor(x => x.ProviderId).NotNull().WithMessage("Elige el proveedor").OverridePropertyName("providerId");
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("note");
    }
}

public sealed class AssignTicketHandler(
    IMaintenanceRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AssignTicketCommand, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> Handle(AssignTicketCommand r, CancellationToken ct)
    {
        var found = await MaintenanceView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<TicketDetailDto>(found.Error!);
        var t = found.Value!;
        var provider = await repo.GetProviderAsync(r.ProviderId!.Value, ct);
        if (provider is null || provider.ComplexId != r.ComplexId) return Result.Failure<TicketDetailDto>(MaintenanceErrors.ProviderNotFound);
        if (!provider.Active) return Result.Failure<TicketDetailDto>(MaintenanceErrors.ProviderInactive);
        var from = t.Status;
        var e = t.Assign(provider.Id, provider.Name, r.Note, await MaintenanceView.ActorAsync(identity, user, ct), clock.GetUtcNow());
        if (e is null) return Result.Failure<TicketDetailDto>(MaintenanceErrors.Transition(from, "Asignado"));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(await MaintenanceView.DetailAsync(repo, t, ct));
    }
}

/// <summary>Pasa a «en curso», «resuelto» o «cerrado». «Asignado» se llega solo asignando; «nuevo» no se vuelve a poner.</summary>
public sealed record ChangeTicketStatusCommand(Guid ComplexId, Guid Id, TicketStatus Target, string? Note) : IRequest<Result<TicketDetailDto>>;

public sealed class ChangeTicketStatusValidator : AbstractValidator<ChangeTicketStatusCommand>
{
    public ChangeTicketStatusValidator()
    {
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("note");
    }
}

public sealed class ChangeTicketStatusHandler(
    IMaintenanceRepository repo, IResidentialRepository complexes, IIdentityService identity, IMaintenanceNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ChangeTicketStatusCommand, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> Handle(ChangeTicketStatusCommand r, CancellationToken ct)
    {
        var found = await MaintenanceView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<TicketDetailDto>(found.Error!);
        var t = found.Value!;
        var from = t.Status;
        var by = await MaintenanceView.ActorAsync(identity, user, ct);
        var now = clock.GetUtcNow();
        var e = r.Target switch
        {
            TicketStatus.InProgress => t.Start(r.Note, by, now),
            TicketStatus.Resolved => t.Resolve(r.Note, by, now),
            TicketStatus.Closed => t.Close(r.Note, by, now),
            _ => null,
        };
        if (e is null) return Result.Failure<TicketDetailDto>(MaintenanceErrors.Transition(from, MaintenanceErrors.Label(r.Target)));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        if (r.Target == TicketStatus.Resolved) await notifier.ResolvedAsync(t, ct);
        return Result.Success(await MaintenanceView.DetailAsync(repo, t, ct));
    }
}

/// <summary>Deshace el último cambio de estado, dentro del primer minuto. El aviso que ya recibió quien pidió el arreglo no se retira (*Supuesto*).</summary>
public sealed record UndoTicketStatusCommand(Guid ComplexId, Guid Id) : IRequest<Result<TicketDetailDto>>;

public sealed class UndoTicketStatusHandler(
    IMaintenanceRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UndoTicketStatusCommand, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> Handle(UndoTicketStatusCommand r, CancellationToken ct)
    {
        var found = await MaintenanceView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<TicketDetailDto>(found.Error!);
        var t = found.Value!;
        if (t.Undo(await MaintenanceView.ActorAsync(identity, user, ct), clock.GetUtcNow()) is not { } e) return Result.Failure<TicketDetailDto>(MaintenanceErrors.CannotUndo);
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(await MaintenanceView.DetailAsync(repo, t, ct));
    }
}

/// <summary>Nota de la administración: la última nota es la que ve el residente.</summary>
public sealed record AddTicketNoteCommand(Guid ComplexId, Guid Id, string? Note) : IRequest<Result<TicketDetailDto>>;

public sealed class AddTicketNoteValidator : AbstractValidator<AddTicketNoteCommand>
{
    public AddTicketNoteValidator()
    {
        RuleFor(x => x.Note).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Escribe la nota").OverridePropertyName("note");
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("Usa máximo 300 caracteres").OverridePropertyName("note");
    }
}

public sealed class AddTicketNoteHandler(
    IMaintenanceRepository repo, IResidentialRepository complexes, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AddTicketNoteCommand, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> Handle(AddTicketNoteCommand r, CancellationToken ct)
    {
        var found = await MaintenanceView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<TicketDetailDto>(found.Error!);
        var t = found.Value!;
        var e = t.AddNote(r.Note!, await MaintenanceView.ActorAsync(identity, user, ct), clock.GetUtcNow());
        if (e is null) return Result.Failure<TicketDetailDto>(MaintenanceErrors.Transition(t.Status, "Nota"));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(await MaintenanceView.DetailAsync(repo, t, ct));
    }
}

public sealed record GetTicketPhotoQuery(Guid ComplexId, Guid Id) : IRequest<Result<ReceiptFile>>;

public sealed class GetTicketPhotoHandler(IMaintenanceRepository repo, IResidentialRepository complexes, IStorageService storage, ICurrentUser user)
    : IRequestHandler<GetTicketPhotoQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetTicketPhotoQuery r, CancellationToken ct)
    {
        var found = await MaintenanceView.OfComplexAsync(repo, complexes, user, r.ComplexId, r.Id, ct);
        if (found.IsFailure) return Result.Failure<ReceiptFile>(found.Error!);
        var key = found.Value!.PhotoKey;
        if (key is null) return Result.Failure<ReceiptFile>(MaintenanceErrors.PhotoMissing);
        return MaintenanceView.Photo(await storage.OpenAsync(key, ct), key) is { } file ? Result.Success(file) : Result.Failure<ReceiptFile>(MaintenanceErrors.PhotoMissing);
    }
}

// ───────────── Residente ─────────────

/// <summary>El residente pide mantenimiento de una zona común. Si está en más de un conjunto, dice cuál.</summary>
public sealed record CreateMyTicketCommand(Guid? ComplexId, string? Area, string? Description, Stream? Photo, string? PhotoExtension)
    : IRequest<Result<MyTicketDto>>, ITicketInput;

public sealed class CreateMyTicketValidator : TicketInputValidator<CreateMyTicketCommand>;

public sealed class CreateMyTicketHandler(
    IMaintenanceRepository repo, IResidentRepository residents, IIdentityService identity, IStorageService storage, IMaintenanceNotifier notifier,
    ICurrentUser user, TimeProvider clock) : IRequestHandler<CreateMyTicketCommand, Result<MyTicketDto>>
{
    public async Task<Result<MyTicketDto>> Handle(CreateMyTicketCommand r, CancellationToken ct)
    {
        var complexIds = (await MyUnits.OfAsync(residents, user, ct)).Select(m => m.ComplexId).Distinct().ToList();
        if (complexIds.Count == 0) return Result.Failure<MyTicketDto>(MaintenanceErrors.NoComplex);
        Guid complexId;
        if (r.ComplexId is { } chosen)
        {
            if (!complexIds.Contains(chosen)) return Result.Failure<MyTicketDto>(MaintenanceErrors.NoComplex);
            complexId = chosen;
        }
        else if (complexIds.Count == 1) complexId = complexIds[0];
        else throw MaintenanceView.Field("complexId", "Elige el conjunto");
        var ticket = await MaintenanceView.NewAsync(
            repo, storage, complexId, r.Area!, r.Description!, r.Photo, r.PhotoExtension, user.UserId, await MaintenanceView.ActorAsync(identity, user, ct), clock.GetUtcNow(), ct);
        await repo.SaveChangesAsync(ct);
        await notifier.CreatedAsync(ticket, ct);
        return Result.Success(MyTickets.One(await repo.GetAsync(ticket.Id, ct) ?? ticket));
    }
}

internal static class MyTickets
{
    public static MyTicketDto One(Ticket t) =>
        new(t.Id, t.Code, t.Area, t.Description, t.Status,
            t.Events.OrderByDescending(e => e.At).FirstOrDefault(e => e.Kind is not (TicketEventKind.Created or TicketEventKind.Reopened) && !string.IsNullOrWhiteSpace(e.Detail))?.Detail,
            t.PhotoKey is not null, t.Status == TicketStatus.Resolved, t.Status == TicketStatus.Resolved && t.ReopenedCount < 1, t.CreatedAt);

    /// <summary>Solo las solicitudes de quien pregunta: nunca las de otras personas.</summary>
    public static async Task<Ticket?> MineAsync(IMaintenanceRepository repo, ICurrentUser user, Guid id, CancellationToken ct)
    {
        var t = await repo.GetAsync(id, ct);
        return t is not null && user.UserId is { } uid && t.RequestedByUserId == uid ? t : null;
    }
}

public sealed record ListMyTicketsQuery : IRequest<Result<IReadOnlyList<MyTicketDto>>>;

public sealed class ListMyTicketsHandler(IMaintenanceRepository repo, ICurrentUser user) : IRequestHandler<ListMyTicketsQuery, Result<IReadOnlyList<MyTicketDto>>>
{
    public async Task<Result<IReadOnlyList<MyTicketDto>>> Handle(ListMyTicketsQuery r, CancellationToken ct) =>
        Result.Success<IReadOnlyList<MyTicketDto>>(user.UserId is { } uid ? (await repo.ListOfUserAsync(uid, ct)).Select(MyTickets.One).ToList() : []);
}

/// <summary>Cuando está resuelta, el residente la confirma (se cierra) o la reabre una sola vez.</summary>
public sealed record AnswerMyTicketCommand(Guid Id, bool Reopen) : IRequest<Result<MyTicketDto>>;

public sealed class AnswerMyTicketHandler(IMaintenanceRepository repo, IIdentityService identity, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<AnswerMyTicketCommand, Result<MyTicketDto>>
{
    public async Task<Result<MyTicketDto>> Handle(AnswerMyTicketCommand r, CancellationToken ct)
    {
        var t = await MyTickets.MineAsync(repo, user, r.Id, ct);
        if (t is null) return Result.Failure<MyTicketDto>(MaintenanceErrors.TicketNotFound);
        var by = await MaintenanceView.ActorAsync(identity, user, ct);
        var now = clock.GetUtcNow();
        var from = t.Status;
        var e = r.Reopen ? t.Reopen(by, now) : t.Close("Confirmado por quien lo pidió", by, now);
        if (e is null)
            return Result.Failure<MyTicketDto>(r.Reopen && from == TicketStatus.Resolved
                ? new Error(ErrorKind.Conflict, "Ya reabriste esta solicitud una vez.", "Si sigue sin resolverse, escribe a la administración.")
                : new Error(ErrorKind.Conflict, "Esta solicitud todavía no está resuelta o ya se cerró. Actualiza la lista."));
        repo.Add(e);
        await repo.SaveChangesAsync(ct);
        return Result.Success(MyTickets.One(await repo.GetAsync(t.Id, ct) ?? t));
    }
}

public sealed record GetMyTicketPhotoQuery(Guid Id) : IRequest<Result<ReceiptFile>>;

public sealed class GetMyTicketPhotoHandler(IMaintenanceRepository repo, IStorageService storage, ICurrentUser user) : IRequestHandler<GetMyTicketPhotoQuery, Result<ReceiptFile>>
{
    public async Task<Result<ReceiptFile>> Handle(GetMyTicketPhotoQuery r, CancellationToken ct)
    {
        var t = await MyTickets.MineAsync(repo, user, r.Id, ct);
        if (t is null) return Result.Failure<ReceiptFile>(MaintenanceErrors.TicketNotFound);
        if (t.PhotoKey is null) return Result.Failure<ReceiptFile>(MaintenanceErrors.PhotoMissing);
        return MaintenanceView.Photo(await storage.OpenAsync(t.PhotoKey, ct), t.PhotoKey) is { } file ? Result.Success(file) : Result.Failure<ReceiptFile>(MaintenanceErrors.PhotoMissing);
    }
}
