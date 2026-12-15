using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Announcements;
using Rexi.Domain.Residential;
using Rexi.Domain.Visitors;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Announcements;

/// <summary>A quiénes llega un comunicado y cómo se nombra la audiencia (F8a, F8 › Casos borde).</summary>
internal sealed class AudienceBook
{
    private readonly IReadOnlyList<Resident> _people;
    private readonly Dictionary<Guid, Guid> _towerOf;
    private readonly Dictionary<Guid, string> _towerName;
    private readonly Dictionary<Guid, string> _unitLabel;

    private AudienceBook(IReadOnlyList<Resident> people, Dictionary<Guid, Guid> towerOf, Dictionary<Guid, string> towerName, Dictionary<Guid, string> unitLabel)
    {
        _people = people;
        _towerOf = towerOf;
        _towerName = towerName;
        _unitLabel = unitLabel;
    }

    public static async Task<AudienceBook> LoadAsync(Guid complexId, IResidentRepository residents, IResidentialRepository complexes, CancellationToken ct)
    {
        // Quien ya no tiene vínculo con la unidad (retirado) no es parte de ninguna audiencia.
        var people = (await residents.ListAsync(complexId, ct)).Where(r => r.Account != ResidentAccount.Retired).ToList();
        var units = await complexes.GetUnitEntitiesAsync(complexId, ct);
        var towers = await complexes.GetTowersAsync(complexId, ct);
        var labels = (await residents.UnitsAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.Label);
        return new AudienceBook(people, units.ToDictionary(u => u.Id, u => u.TowerId), towers.ToDictionary(t => t.Id, t => t.Name), labels);
    }

    public string UnitLabel(Guid unitId) => _unitLabel.GetValueOrDefault(unitId, "");

    public bool HasTower(Guid id) => _towerName.ContainsKey(id);

    public bool HasUnit(Guid id) => _towerOf.ContainsKey(id);

    public static bool Matches(Announcement a, Resident r, Func<Guid, Guid?> towerOf) => a.Includes(r.Relation, r.UnitId, towerOf(r.UnitId));

    public bool Matches(Announcement a, Resident r) => Matches(a, r, u => _towerOf.TryGetValue(u, out var t) ? t : null);

    /// <summary>Residentes de la audiencia, con o sin cuenta activa.</summary>
    public IReadOnlyList<Resident> Of(Announcement a) => _people.Where(r => Matches(a, r)).ToList();

    /// <summary>Usuarios con cuenta activa que lo reciben (una persona con dos unidades cuenta una vez).</summary>
    public static HashSet<Guid> Recipients(IEnumerable<Resident> audience) =>
        audience.Where(r => r.Account == ResidentAccount.Active && r.UserId is not null).Select(r => r.UserId!.Value).ToHashSet();

    public static IReadOnlyList<Resident> NotReached(IEnumerable<Resident> audience) =>
        audience.Where(r => r.Account != ResidentAccount.Active || r.UserId is null).ToList();

    public string Text(Announcement a)
    {
        var baseText = a.Audience switch
        {
            AudienceKind.Towers => string.Join(" y ", a.TowerIds.Select(t => _towerName.GetValueOrDefault(t, "")).Where(n => n != "")),
            AudienceKind.Units => a.UnitIds.Count <= 3 ? string.Join(", ", a.UnitIds.Select(UnitLabel)) : $"{a.UnitIds.Count} unidades",
            _ => "Todo el conjunto",
        };
        return baseText + a.Role switch { AudienceRole.Owner => ", solo propietarios", AudienceRole.Tenant => ", solo arrendatarios", _ => "" };
    }
}

internal static class AnnouncementText
{
    /// <summary>En UTC: Postgres guarda <c>timestamptz</c> solo con desfase 0. Los días se cuentan en hora de Colombia.</summary>
    public static DateTimeOffset Now(TimeProvider clock) => clock.GetUtcNow();

    public static DateOnly Day(DateTimeOffset t) => DateOnly.FromDateTime(Colombia.Local(t).DateTime);

    /// <summary>Lo que ve la administradora: un programado cuya hora pasó ya cuenta como publicado.</summary>
    public static AnnouncementStatus Shown(Announcement a, DateTimeOffset now) => a.LiveAt(now) ? AnnouncementStatus.Published : a.Status;

    public static AudienceDto Audience(Announcement a) => new(a.Audience, a.TowerIds, a.UnitIds, a.Role);

    public static string AccountText(Resident r) => r.Account switch
    {
        ResidentAccount.Invited => "Invitación sin aceptar",
        ResidentAccount.NoAccount => "Sin cuenta",
        _ => "Retirada",
    };

    public static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };

    public static string ContentType(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        _ => "image/jpeg",
    };
}

/// <summary>Campos del formulario A6 Nuevo comunicado.</summary>
public sealed record AnnouncementInput(
    string? Title, string? Body, AudienceKind Audience, IReadOnlyList<Guid>? TowerIds, IReadOnlyList<Guid>? UnitIds, AudienceRole Role,
    DateOnly? ImportantUntil, DateTimeOffset? PublishAt, Stream? Attachment, string? AttachmentName, bool RemoveAttachment = false);

public interface IAnnouncementForm
{
    AnnouncementInput Input { get; }
}

/// <summary>Campos obligatorios del formulario; las llaves son las del formulario para mostrar el error en su campo.</summary>
public abstract class AnnouncementFormValidator<T> : AbstractValidator<T> where T : IAnnouncementForm
{
    protected AnnouncementFormValidator()
    {
        RuleFor(x => x.Input.Title).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el título").OverridePropertyName("title");
        RuleFor(x => x.Input.Title).MaximumLength(80).WithMessage("Usa máximo 80 caracteres").OverridePropertyName("title");
        RuleFor(x => x.Input.Body).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Escribe el comunicado").OverridePropertyName("body");
        RuleFor(x => x.Input.Body).MaximumLength(1200).WithMessage("Usa máximo 1.200 caracteres").OverridePropertyName("body");
        RuleFor(x => x.Input.TowerIds).Must(t => t is { Count: > 0 }).When(x => x.Input.Audience == AudienceKind.Towers)
            .WithMessage("Elige al menos una torre").OverridePropertyName("audience");
        RuleFor(x => x.Input.UnitIds).Must(u => u is { Count: > 0 }).When(x => x.Input.Audience == AudienceKind.Units)
            .WithMessage("Agrega al menos una unidad").OverridePropertyName("audience");
    }
}

/// <summary>Reglas que comparten crear y editar: fechas, audiencia con alguien que lo reciba y adjunto.</summary>
internal static class AnnouncementForm
{
    public static void Check(AnnouncementInput i, AudienceBook book, bool schedulable, DateTimeOffset now)
    {
        if (i.Audience == AudienceKind.Towers && i.TowerIds!.Any(t => !book.HasTower(t))) throw Field("audience", "Elige una torre del conjunto");
        if (i.Audience == AudienceKind.Units && i.UnitIds!.Any(u => !book.HasUnit(u))) throw Field("audience", "Agrega unidades del conjunto");
        var probe = Draft(i);
        if (AudienceBook.Recipients(book.Of(probe)).Count == 0) throw Field("audience", "Nadie lo va a recibir. Cambia la audiencia.");
        if (schedulable && i.PublishAt is { } at && at <= now) throw Field("publishAt", "Elige una fecha y hora futuras");
        var from = AnnouncementText.Day(schedulable && i.PublishAt is { } p ? p : now);
        if (i.ImportantUntil is { } until && until < from) throw Field("importantUntil", "Debe ser el día de publicación o después");
        if (i.Attachment is not null && (!AnnouncementText.Extensions.Contains(Path.GetExtension(i.AttachmentName ?? ""))
            || (i.Attachment.CanSeek && i.Attachment.Length > AnnouncementLimits.MaxAttachmentBytes)))
            throw Field("attachment", "Ese archivo no sirve. Sube un PDF, JPG o PNG de hasta 10 MB");
    }

    /// <summary>Un comunicado sin guardar con la audiencia del formulario, para contar el alcance.</summary>
    public static Announcement Draft(AnnouncementInput i) => new()
    {
        Title = "", Body = "", AuthorName = "", Audience = i.Audience, Role = i.Role,
        TowerIds = i.Audience == AudienceKind.Towers ? [.. i.TowerIds ?? []] : [],
        UnitIds = i.Audience == AudienceKind.Units ? [.. i.UnitIds ?? []] : [],
    };

    public static void Apply(Announcement a, AnnouncementInput i)
    {
        var d = Draft(i);
        a.Title = i.Title!.Trim();
        a.Body = i.Body!.Trim();
        a.Audience = d.Audience;
        a.Role = d.Role;
        a.TowerIds = d.TowerIds;
        a.UnitIds = d.UnitIds;
        a.ImportantUntil = i.ImportantUntil;
    }

    public static async Task AttachAsync(Announcement a, AnnouncementInput i, IStorageService storage, CancellationToken ct)
    {
        if (i.Attachment is null && !i.RemoveAttachment) return;
        var old = a.AttachmentKey;
        a.AttachmentKey = null;
        a.AttachmentName = null;
        if (i.Attachment is not null)
        {
            a.AttachmentKey = await storage.SaveAsync(i.Attachment, "comunicados", Path.GetExtension(i.AttachmentName!).ToLowerInvariant(), ct);
            a.AttachmentName = Path.GetFileName(i.AttachmentName!);
        }
        if (old is not null) await storage.DeleteAsync(old, ct);
    }

    private static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });
}

/// <summary>A6 Comunicados (CU-1.08.03): todos menos los programados cancelados; la pestaña filtra en el cliente.</summary>
public sealed record GetAnnouncementsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<AnnouncementRowDto>>>;

public sealed class GetAnnouncementsHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetAnnouncementsQuery, Result<IReadOnlyList<AnnouncementRowDto>>>
{
    public async Task<Result<IReadOnlyList<AnnouncementRowDto>>> Handle(GetAnnouncementsQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<IReadOnlyList<AnnouncementRowDto>>(access.Error!);
        var now = AnnouncementText.Now(clock);
        var list = (await repo.ListAsync(r.ComplexId, ct)).Where(a => a.Status != AnnouncementStatus.Cancelled).ToList();
        var book = await AudienceBook.LoadAsync(r.ComplexId, residents, complexes, ct);
        var readers = await repo.ReadersAsync(list.Select(a => a.Id).ToList(), ct);
        IReadOnlyList<AnnouncementRowDto> rows = list.Select(a =>
        {
            var recipients = AudienceBook.Recipients(book.Of(a));
            return new AnnouncementRowDto(
                a.Id, a.Title, AnnouncementText.Shown(a, now), a.PublishAt, book.Text(a), a.ImportantUntil, a.Edited,
                readers[a.Id].Count(recipients.Contains), recipients.Count);
        }).ToList();
        return Result.Success(rows);
    }
}

/// <summary>A6 Detalle (CU-1.08.03): lecturas y quiénes no lo recibieron, con el estado de su cuenta.</summary>
public sealed record GetAnnouncementQuery(Guid ComplexId, Guid Id) : IRequest<Result<AnnouncementDetailDto>>;

public sealed class GetAnnouncementHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetAnnouncementQuery, Result<AnnouncementDetailDto>>
{
    public async Task<Result<AnnouncementDetailDto>> Handle(GetAnnouncementQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<AnnouncementDetailDto>(access.Error!);
        var a = await repo.GetAsync(r.Id, ct);
        if (a is null || a.ComplexId != r.ComplexId || a.Status == AnnouncementStatus.Cancelled) return Result.Failure<AnnouncementDetailDto>(AnnouncementErrors.NotFound);
        var now = AnnouncementText.Now(clock);
        var book = await AudienceBook.LoadAsync(r.ComplexId, residents, complexes, ct);
        var audience = book.Of(a);
        var recipients = AudienceBook.Recipients(audience);
        var readers = await repo.ReadersAsync([a.Id], ct);
        var notReached = AudienceBook.NotReached(audience)
            .OrderBy(x => book.UnitLabel(x.UnitId), StringComparer.Ordinal)
            .Select(x => new NotReachedDto(x.Id, book.UnitLabel(x.UnitId), AnnouncementText.AccountText(x), x.FullName,
                x.Relation == ResidentRelation.Owner ? "Propietario" : "Arrendatario", x.Phone))
            .ToList();
        return Result.Success(new AnnouncementDetailDto(
            a.Id, a.Title, a.Body, a.AttachmentName, AnnouncementText.Shown(a, now), a.PublishAt, AnnouncementText.Audience(a), book.Text(a),
            a.ImportantUntil, a.Edited, a.AuthorName, readers[a.Id].Count(recipients.Contains), recipients.Count, notReached));
    }
}

/// <summary>CU-1.08.01: antes de publicar se dice cuántos lo reciben y cuántos no tienen cuenta activa.</summary>
public sealed record GetAnnouncementReachQuery(Guid ComplexId, AudienceDto Audience) : IRequest<Result<ReachDto>>;

public sealed class GetAnnouncementReachHandler(IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user)
    : IRequestHandler<GetAnnouncementReachQuery, Result<ReachDto>>
{
    public async Task<Result<ReachDto>> Handle(GetAnnouncementReachQuery r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<ReachDto>(access.Error!);
        var book = await AudienceBook.LoadAsync(r.ComplexId, residents, complexes, ct);
        var a = AnnouncementForm.Draft(new AnnouncementInput("", "", r.Audience.Kind, r.Audience.TowerIds, r.Audience.UnitIds, r.Audience.Role, null, null, null, null));
        var audience = book.Of(a);
        return Result.Success(new ReachDto(AudienceBook.Recipients(audience).Count, AudienceBook.NotReached(audience).Count));
    }
}

/// <summary>CU-1.08.01: publicar ahora o programar. Al publicar se avisa a quien tiene cuenta activa.</summary>
public sealed record CreateAnnouncementCommand(Guid ComplexId, AnnouncementInput Input) : IRequest<Result<Guid>>, IAnnouncementForm;

public sealed class CreateAnnouncementValidator : AnnouncementFormValidator<CreateAnnouncementCommand>;

public sealed class CreateAnnouncementHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, IIdentityService identity,
    IStorageService storage, IAnnouncementNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateAnnouncementCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateAnnouncementCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure<Guid>(access.Error!);
        var now = AnnouncementText.Now(clock);
        var book = await AudienceBook.LoadAsync(r.ComplexId, residents, complexes, ct);
        AnnouncementForm.Check(r.Input, book, schedulable: true, now);
        var author = await identity.FindByIdAsync(user.UserId!.Value, ct);
        var a = new Announcement
        {
            ComplexId = r.ComplexId, Title = "", Body = "", AuthorUserId = user.UserId!.Value, AuthorName = author?.FullName ?? "", CreatedAt = now,
            Status = r.Input.PublishAt is null ? AnnouncementStatus.Published : AnnouncementStatus.Scheduled,
            PublishAt = (r.Input.PublishAt ?? now).ToUniversalTime(),
        };
        AnnouncementForm.Apply(a, r.Input);
        await AnnouncementForm.AttachAsync(a, r.Input, storage, ct);
        repo.Add(a);
        await repo.SaveChangesAsync(ct);
        if (a.Status == AnnouncementStatus.Published) await notifier.PublishedAsync(a, AudienceBook.Recipients(book.Of(a)).Count, ct);
        return Result.Success(a.Id);
    }
}

/// <summary>CU-1.08.02: editar un publicado deja la marca «Editado»; un programado se edita hasta su hora o se publica ya (sin <c>publishAt</c>).</summary>
public sealed record UpdateAnnouncementCommand(Guid ComplexId, Guid Id, AnnouncementInput Input) : IRequest<Result>, IAnnouncementForm;

public sealed class UpdateAnnouncementValidator : AnnouncementFormValidator<UpdateAnnouncementCommand>;

public sealed class UpdateAnnouncementHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, IStorageService storage,
    IAnnouncementNotifier notifier, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<UpdateAnnouncementCommand, Result>
{
    public async Task<Result> Handle(UpdateAnnouncementCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var a = await repo.GetAsync(r.Id, ct);
        if (a is null || a.ComplexId != r.ComplexId || a.Status == AnnouncementStatus.Cancelled) return Result.Failure(AnnouncementErrors.NotFound);
        if (a.Status == AnnouncementStatus.Withdrawn) return Result.Failure(AnnouncementErrors.NotEditable);
        var now = AnnouncementText.Now(clock);
        var live = a.LiveAt(now);
        var book = await AudienceBook.LoadAsync(r.ComplexId, residents, complexes, ct);
        AnnouncementForm.Check(r.Input, book, schedulable: !live, now);
        AnnouncementForm.Apply(a, r.Input);
        await AnnouncementForm.AttachAsync(a, r.Input, storage, ct);
        if (live)
        {
            a.Status = AnnouncementStatus.Published;
            a.Edited = true;
        }
        else if (r.Input.PublishAt is { } at)
        {
            a.PublishAt = at.ToUniversalTime();
        }
        else
        {
            // Un programado que se cambia a «Publicar ahora».
            a.Status = AnnouncementStatus.Published;
            a.PublishAt = now;
        }
        await repo.SaveChangesAsync(ct);
        if (!live && a.Status == AnnouncementStatus.Published) await notifier.PublishedAsync(a, AudienceBook.Recipients(book.Of(a)).Count, ct);
        return Result.Success();
    }
}

/// <summary>CU-1.08.02: retirar lo oculta a los residentes y queda en «Retirados». Nada se borra.</summary>
public sealed record WithdrawAnnouncementCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class WithdrawAnnouncementHandler(IAnnouncementRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<WithdrawAnnouncementCommand, Result>
{
    public async Task<Result> Handle(WithdrawAnnouncementCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var a = await repo.GetAsync(r.Id, ct);
        if (a is null || a.ComplexId != r.ComplexId || a.Status == AnnouncementStatus.Cancelled) return Result.Failure(AnnouncementErrors.NotFound);
        var now = AnnouncementText.Now(clock);
        if (!a.LiveAt(now)) return Result.Failure(AnnouncementErrors.NotEditable);
        a.Status = AnnouncementStatus.Withdrawn;
        a.WithdrawnAt = now;
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>CU-1.08.02: un programado se cancela hasta su hora. No se publica ni queda en las listas.</summary>
public sealed record CancelScheduledAnnouncementCommand(Guid ComplexId, Guid Id) : IRequest<Result>;

public sealed class CancelScheduledAnnouncementHandler(IAnnouncementRepository repo, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CancelScheduledAnnouncementCommand, Result>
{
    public async Task<Result> Handle(CancelScheduledAnnouncementCommand r, CancellationToken ct)
    {
        var access = await ComplexAccess.LoadAsync(complexes, user, r.ComplexId, ct);
        if (access.IsFailure) return Result.Failure(access.Error!);
        var a = await repo.GetAsync(r.Id, ct);
        if (a is null || a.ComplexId != r.ComplexId || a.Status == AnnouncementStatus.Cancelled) return Result.Failure(AnnouncementErrors.NotFound);
        if (a.Status != AnnouncementStatus.Scheduled) return Result.Failure(AnnouncementErrors.NotEditable);
        if (a.LiveAt(AnnouncementText.Now(clock))) return Result.Failure(AnnouncementErrors.AlreadyPublished);
        a.Status = AnnouncementStatus.Cancelled;
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

/// <summary>Publica los programados cuya hora llegó y avisa a los residentes. Lo corre el worker cada minuto.</summary>
public sealed record PublishDueAnnouncementsCommand : IRequest<int>;

public sealed class PublishDueAnnouncementsHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, IAnnouncementNotifier notifier, TimeProvider clock)
    : IRequestHandler<PublishDueAnnouncementsCommand, int>
{
    public async Task<int> Handle(PublishDueAnnouncementsCommand r, CancellationToken ct)
    {
        var due = await repo.DueAsync(AnnouncementText.Now(clock), ct);
        foreach (var a in due) a.Status = AnnouncementStatus.Published;
        await repo.SaveChangesAsync(ct);
        foreach (var group in due.GroupBy(a => a.ComplexId))
        {
            var book = await AudienceBook.LoadAsync(group.Key, residents, complexes, ct);
            foreach (var a in group) await notifier.PublishedAsync(a, AudienceBook.Recipients(book.Of(a)).Count, ct);
        }
        return due.Count;
    }
}

/// <summary>Las filas del residente (sin retirar) y qué comunicados le tocan.</summary>
internal static class MyAnnouncements
{
    public static async Task<IReadOnlyList<(Announcement A, bool Read)>> ListAsync(
        IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var mine = (await residents.OfUserAsync(userId, ct)).Where(r => r.Account != ResidentAccount.Retired).ToList();
        var result = new List<Announcement>();
        foreach (var complexId in mine.Select(r => r.ComplexId).Distinct())
        {
            var units = (await complexes.GetUnitEntitiesAsync(complexId, ct)).ToDictionary(u => u.Id, u => u.TowerId);
            var rows = mine.Where(r => r.ComplexId == complexId).ToList();
            result.AddRange((await repo.ListAsync(complexId, ct)).Where(a =>
                a.LiveAt(now) && rows.Any(me => AudienceBook.Matches(a, me, u => units.TryGetValue(u, out var t) ? t : null))));
        }
        var readers = await repo.ReadersAsync(result.Select(a => a.Id).ToList(), ct);
        return result.OrderByDescending(a => a.PublishAt).Select(a => (a, readers[a.Id].Contains(userId))).ToList();
    }

    public static MyAnnouncementDto ToDto(Announcement a, bool read) =>
        new(a.Id, a.Title, a.Body, a.AttachmentName, a.PublishAt, a.ImportantUntil, a.Edited, read);
}

/// <summary>C5 Comunicados (CU-1.08.04): solo los publicados de su audiencia, los más nuevos primero.</summary>
public sealed record GetMyAnnouncementsQuery : IRequest<Result<IReadOnlyList<MyAnnouncementDto>>>;

public sealed class GetMyAnnouncementsHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyAnnouncementsQuery, Result<IReadOnlyList<MyAnnouncementDto>>>
{
    public async Task<Result<IReadOnlyList<MyAnnouncementDto>>> Handle(GetMyAnnouncementsQuery r, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return Result.Failure<IReadOnlyList<MyAnnouncementDto>>(AnnouncementErrors.NotFound);
        var list = await MyAnnouncements.ListAsync(repo, residents, complexes, uid, AnnouncementText.Now(clock), ct);
        IReadOnlyList<MyAnnouncementDto> dtos = list.Select(x => MyAnnouncements.ToDto(x.A, x.Read)).ToList();
        return Result.Success(dtos);
    }
}

/// <summary>C5 Detalle: abrirlo cuenta como leído. Uno retirado explica que se retiró.</summary>
public sealed record GetMyAnnouncementQuery(Guid Id) : IRequest<Result<MyAnnouncementDto>>;

public sealed class GetMyAnnouncementHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetMyAnnouncementQuery, Result<MyAnnouncementDto>>
{
    public async Task<Result<MyAnnouncementDto>> Handle(GetMyAnnouncementQuery r, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return Result.Failure<MyAnnouncementDto>(AnnouncementErrors.NotFound);
        var now = AnnouncementText.Now(clock);
        var mine = (await residents.OfUserAsync(uid, ct)).Where(x => x.Account != ResidentAccount.Retired).ToList();
        var a = await repo.GetAsync(r.Id, ct);
        if (a is null || !mine.Any(m => m.ComplexId == a.ComplexId)) return Result.Failure<MyAnnouncementDto>(AnnouncementErrors.NotFound);
        var units = (await complexes.GetUnitEntitiesAsync(a.ComplexId, ct)).ToDictionary(u => u.Id, u => u.TowerId);
        var forMe = mine.Any(me => me.ComplexId == a.ComplexId && AudienceBook.Matches(a, me, u => units.TryGetValue(u, out var t) ? t : null));
        if (!forMe) return Result.Failure<MyAnnouncementDto>(AnnouncementErrors.NotFound);
        if (a.Status == AnnouncementStatus.Withdrawn) return Result.Failure<MyAnnouncementDto>(AnnouncementErrors.Withdrawn);
        if (!a.LiveAt(now)) return Result.Failure<MyAnnouncementDto>(AnnouncementErrors.NotFound);
        var read = await repo.WasReadAsync(a.Id, uid, ct);
        if (!read)
        {
            repo.Add(new AnnouncementRead { AnnouncementId = a.Id, UserId = uid, ReadAt = now });
            await repo.SaveChangesAsync(ct);
        }
        return Result.Success(MyAnnouncements.ToDto(a, true));
    }
}

/// <summary>El adjunto, para la administradora del conjunto o para un residente al que le llegó.</summary>
public sealed record GetAnnouncementFileQuery(Guid Id, Guid? ComplexId) : IRequest<Result<AnnouncementFile>>;

public sealed class GetAnnouncementFileHandler(
    IAnnouncementRepository repo, IResidentRepository residents, IResidentialRepository complexes, IStorageService storage, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetAnnouncementFileQuery, Result<AnnouncementFile>>
{
    public async Task<Result<AnnouncementFile>> Handle(GetAnnouncementFileQuery r, CancellationToken ct)
    {
        if (r.ComplexId is { } complexId)
        {
            var access = await ComplexAccess.LoadAsync(complexes, user, complexId, ct);
            if (access.IsFailure) return Result.Failure<AnnouncementFile>(access.Error!);
            var a = await repo.GetAsync(r.Id, ct);
            if (a is null || a.ComplexId != complexId) return Result.Failure<AnnouncementFile>(AnnouncementErrors.NotFound);
            return await OpenAsync(a, ct);
        }
        var mine = await new GetMyAnnouncementHandler(repo, residents, complexes, user, clock).Handle(new GetMyAnnouncementQuery(r.Id), ct);
        if (mine.IsFailure) return Result.Failure<AnnouncementFile>(mine.Error!);
        return await OpenAsync((await repo.GetAsync(r.Id, ct))!, ct);
    }

    private async Task<Result<AnnouncementFile>> OpenAsync(Announcement a, CancellationToken ct)
    {
        var s = a.AttachmentKey is null ? null : await storage.OpenAsync(a.AttachmentKey, ct);
        if (s is null) return Result.Failure<AnnouncementFile>(AnnouncementErrors.NoAttachment);
        return Result.Success(new AnnouncementFile(s, AnnouncementText.ContentType(a.AttachmentName!), a.AttachmentName!));
    }
}
