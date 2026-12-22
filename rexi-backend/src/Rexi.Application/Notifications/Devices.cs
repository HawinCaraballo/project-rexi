using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Notifications;

namespace Rexi.Application.Notifications;

/// <summary>Por dónde se puede avisar además de la app: si hay proveedor y cuántos dispositivos registró la persona para push.</summary>
public sealed record NotificationChannelsDto(bool Email, bool Push, int Devices);

public sealed record GetChannelsQuery : IRequest<Result<NotificationChannelsDto>>;

public sealed class GetChannelsHandler(INotificationRepository repo, IEnumerable<IExternalNotificationChannel> channels, ICurrentUser user)
    : IRequestHandler<GetChannelsQuery, Result<NotificationChannelsDto>>
{
    public async Task<Result<NotificationChannelsDto>> Handle(GetChannelsQuery r, CancellationToken ct)
    {
        var active = channels.Select(c => c.Channel).ToHashSet();
        var devices = user.UserId is { } uid ? (await repo.DevicesAsync(uid, ct)).Count : 0;
        return Result.Success(new NotificationChannelsDto(active.Contains(NotificationChannel.Email), active.Contains(NotificationChannel.Push), devices));
    }
}

/// <summary>Registra el dispositivo para push. Si el mismo dispositivo lo usa otra cuenta, pasa a la nueva.</summary>
public sealed record RegisterPushDeviceCommand(string? Token) : IRequest<Result>;

public sealed class RegisterPushDeviceValidator : AbstractValidator<RegisterPushDeviceCommand>
{
    public RegisterPushDeviceValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("Falta el identificador del dispositivo").OverridePropertyName("token");
        RuleFor(x => x.Token).MaximumLength(PushDevice.MaxToken).WithMessage("El identificador del dispositivo no es válido").OverridePropertyName("token");
    }
}

public sealed class RegisterPushDeviceHandler(INotificationRepository repo, ICurrentUser user, TimeProvider clock) : IRequestHandler<RegisterPushDeviceCommand, Result>
{
    private const int MaxDevices = 10;

    public async Task<Result> Handle(RegisterPushDeviceCommand r, CancellationToken ct)
    {
        if (user.UserId is not { } uid) return Result.Success();
        var token = r.Token!.Trim();
        var now = clock.GetUtcNow();
        if (await repo.DeviceAsync(token, ct) is { } known)
        {
            known.UserId = uid;
            known.SeenAt = now;
        }
        else
        {
            var mine = await repo.DevicesAsync(uid, ct);
            foreach (var old in mine.OrderByDescending(d => d.SeenAt).Skip(MaxDevices - 1)) repo.Remove(old);
            repo.Add(new PushDevice { UserId = uid, Token = token, SeenAt = now });
        }
        try
        {
            await repo.SaveChangesAsync(ct);
        }
        catch (ConflictException)
        {
            // La misma página lo registró dos veces a la vez: ya quedó.
        }
        return Result.Success();
    }
}

public sealed record RemovePushDeviceCommand(string? Token) : IRequest<Result>;

public sealed class RemovePushDeviceHandler(INotificationRepository repo, ICurrentUser user) : IRequestHandler<RemovePushDeviceCommand, Result>
{
    public async Task<Result> Handle(RemovePushDeviceCommand r, CancellationToken ct)
    {
        if (r.Token is { Length: > 0 } token && await repo.DeviceAsync(token.Trim(), ct) is { } d && d.UserId == user.UserId)
        {
            repo.Remove(d);
            await repo.SaveChangesAsync(ct);
        }
        return Result.Success();
    }
}
