using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Notifications;

namespace Rexi.Application.Notifications;

// ───────────── Bandeja de quien pregunta ─────────────

public sealed record ListMyNotificationsQuery(int Page, int PageSize) : IRequest<Result<NotificationPageDto>>;

public sealed class ListMyNotificationsValidator : AbstractValidator<ListMyNotificationsQuery>
{
    public ListMyNotificationsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o más").OverridePropertyName("page");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("Pide entre 1 y 100 por página").OverridePropertyName("pageSize");
    }
}

/// <summary>De la más reciente a la más antigua. Solo las del usuario: nunca las de otra persona.</summary>
public sealed class ListMyNotificationsHandler(INotificationRepository repo, ICurrentUser user) : IRequestHandler<ListMyNotificationsQuery, Result<NotificationPageDto>>
{
    public async Task<Result<NotificationPageDto>> Handle(ListMyNotificationsQuery r, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return Result.Success(new NotificationPageDto([], 0, 0, r.Page, r.PageSize));
        var (rows, total) = await repo.ListAsync(uid, r.Page, r.PageSize, ct);
        return Result.Success(new NotificationPageDto(
            rows.Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Body, n.Link, n.CreatedAt, n.Read)).ToList(), total, await repo.UnreadAsync(uid, ct), r.Page, r.PageSize));
    }
}

public sealed record GetUnreadCountQuery : IRequest<Result<int>>;

public sealed class GetUnreadCountHandler(INotificationRepository repo, ICurrentUser user) : IRequestHandler<GetUnreadCountQuery, Result<int>>
{
    public async Task<Result<int>> Handle(GetUnreadCountQuery r, CancellationToken ct) =>
        Result.Success(user.UserId is { } uid ? await repo.UnreadAsync(uid, ct) : 0);
}

/// <summary>Al abrirla queda leída. Una ajena responde 404, como si no existiera.</summary>
public sealed record MarkNotificationReadCommand(Guid Id) : IRequest<Result>;

public sealed class MarkNotificationReadHandler(INotificationRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<MarkNotificationReadCommand, Result>
{
    public async Task<Result> Handle(MarkNotificationReadCommand r, CancellationToken ct)
    {
        var n = await repo.GetAsync(r.Id, ct);
        if (n is null || user.UserId != n.UserId) return Result.Failure(NotificationErrors.NotFound);
        n.MarkRead(clock.GetUtcNow());
        await repo.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed record MarkAllNotificationsReadCommand : IRequest<Result>;

public sealed class MarkAllNotificationsReadHandler(INotificationRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<MarkAllNotificationsReadCommand, Result>
{
    public async Task<Result> Handle(MarkAllNotificationsReadCommand r, CancellationToken ct)
    {
        if (user.UserId is { } uid) await repo.MarkAllReadAsync(uid, clock.GetUtcNow(), ct);
        return Result.Success();
    }
}

// ───────────── Preferencias ─────────────

internal static class PreferenceView
{
    public static IReadOnlyList<PreferenceRowDto> Rows(IReadOnlyList<NotificationPreference> saved, string? role)
    {
        var by = saved.ToDictionary(p => (p.Type, p.Channel), p => p.Enabled);
        return Enum.GetValues<NotificationType>().Where(type => NotificationRules.Reaches(type, role)).Select(type =>
        {
            var critical = NotificationRules.IsCritical(type);
            bool On(NotificationChannel c) => (c == NotificationChannel.InApp && critical) || by.GetValueOrDefault((type, c), true);
            return new PreferenceRowDto(type, critical, On(NotificationChannel.InApp), On(NotificationChannel.Email), On(NotificationChannel.Push));
        }).ToList();
    }
}

public sealed record GetPreferencesQuery : IRequest<Result<IReadOnlyList<PreferenceRowDto>>>;

public sealed class GetPreferencesHandler(INotificationRepository repo, ICurrentUser user) : IRequestHandler<GetPreferencesQuery, Result<IReadOnlyList<PreferenceRowDto>>>
{
    public async Task<Result<IReadOnlyList<PreferenceRowDto>>> Handle(GetPreferencesQuery r, CancellationToken ct) =>
        Result.Success(PreferenceView.Rows(user.UserId is { } uid ? await repo.PreferencesOfAsync(uid, ct) : [], user.Role));
}

public sealed record PreferenceInput(NotificationType? Type, bool InApp, bool Email, bool Push);

/// <summary>Guarda los canales por tipo. En un aviso crítico la app queda activa aunque llegue apagada.</summary>
public sealed record SavePreferencesCommand(IReadOnlyList<PreferenceInput>? Rows) : IRequest<Result<IReadOnlyList<PreferenceRowDto>>>;

public sealed class SavePreferencesValidator : AbstractValidator<SavePreferencesCommand>
{
    public SavePreferencesValidator()
    {
        RuleFor(x => x.Rows).NotNull().WithMessage("Envía las preferencias").OverridePropertyName("rows");
        RuleForEach(x => x.Rows).Must(p => p.Type is not null && Enum.IsDefined(p.Type.Value)).WithMessage("Elige un tipo de aviso válido").OverridePropertyName("rows");
    }
}

public sealed class SavePreferencesHandler(INotificationRepository repo, ICurrentUser user) : IRequestHandler<SavePreferencesCommand, Result<IReadOnlyList<PreferenceRowDto>>>
{
    public async Task<Result<IReadOnlyList<PreferenceRowDto>>> Handle(SavePreferencesCommand r, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return Result.Success(PreferenceView.Rows([], user.Role));
        var saved = (await repo.PreferencesOfAsync(uid, ct)).ToList();
        foreach (var row in r.Rows!.DistinctBy(x => x.Type))
        {
            var critical = NotificationRules.IsCritical(row.Type!.Value);
            foreach (var (channel, enabled) in new[] { (NotificationChannel.InApp, critical || row.InApp), (NotificationChannel.Email, row.Email), (NotificationChannel.Push, row.Push) })
            {
                var existing = saved.FirstOrDefault(p => p.Type == row.Type && p.Channel == channel);
                if (existing is not null) existing.Enabled = enabled;
                else
                {
                    var p = new NotificationPreference { UserId = uid, Type = row.Type.Value, Channel = channel, Enabled = enabled };
                    repo.Add(p);
                    saved.Add(p);
                }
            }
        }
        await repo.SaveChangesAsync(ct);
        return Result.Success(PreferenceView.Rows(saved, user.Role));
    }
}
