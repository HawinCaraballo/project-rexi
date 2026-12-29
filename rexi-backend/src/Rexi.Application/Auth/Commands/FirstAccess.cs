using FluentValidation;
using MediatR;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Staff;
using Rexi.Domain.Residential;

namespace Rexi.Application.Auth.Commands;

/// <summary>
/// Primer ingreso con la contraseña temporal que entregó la administración: se cambia por una propia antes de tener sesión.
/// </summary>
public sealed record FirstPasswordCommand(string Email, string Password, string NewPassword) : IRequest<Result<AuthSession>>;

public sealed class FirstPasswordValidator : AbstractValidator<FirstPasswordCommand>
{
    public FirstPasswordValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Escribe tu correo.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Escribe tu contraseña.");
        RuleFor(x => x.NewPassword).ValidNewPassword();
        RuleFor(x => x.NewPassword).NotEqual(x => x.Password).WithMessage("Elige una distinta a la temporal.");
    }
}

public sealed class FirstPasswordHandler(IIdentityService identity, ITokenService tokens, IRefreshTokenStore store, IResidentialRepository complexes)
    : IRequestHandler<FirstPasswordCommand, Result<AuthSession>>
{
    public async Task<Result<AuthSession>> Handle(FirstPasswordCommand request, CancellationToken ct)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), ct);
        if (user is null) return Result.Failure<AuthSession>(AuthErrors.InvalidCredentials);
        switch (await identity.CheckPasswordAsync(user.Id, request.Password, ct))
        {
            case PasswordCheck.Temporary: break;
            case PasswordCheck.LockedOut: return Result.Failure<AuthSession>(AuthErrors.LockedOut);
            case PasswordCheck.TemporaryExpired: return Result.Failure<AuthSession>(AuthErrors.TemporaryPasswordExpired);
            default: return Result.Failure<AuthSession>(AuthErrors.InvalidCredentials);
        }
        var errors = await identity.SetOwnPasswordAsync(user.Id, request.NewPassword, ct);
        if (errors.Count > 0) return Result.Failure<AuthSession>(new Error(ErrorKind.Validation, "No pudimos guardar esa contraseña. Prueba con otra."));
        return Result.Success(await SessionFactory.CreateAsync(user, tokens, store, complexes, ct));
    }
}

/// <summary>Portería: ingresar con usuario y PIN (E09 › CU-1.09.09). El error no dice cuál de los dos falló.</summary>
public sealed record PinLoginCommand(string Username, string Pin) : IRequest<Result<AuthSession>>;

public sealed class PinLoginValidator : AbstractValidator<PinLoginCommand>
{
    public PinLoginValidator()
    {
        RuleFor(x => x.Username).NotEmpty().WithMessage("Escribe tu usuario");
        RuleFor(x => x.Pin).NotEmpty().WithMessage("Escribe tu PIN");
    }
}

public sealed class PinLoginHandler(IStaffRepository staff, ITokenService tokens, IRefreshTokenStore store, IResidentialRepository complexes)
    : IRequestHandler<PinLoginCommand, Result<AuthSession>>
{
    public async Task<Result<AuthSession>> Handle(PinLoginCommand request, CancellationToken ct)
    {
        var (user, error) = await PinAccess.CheckAsync(staff, request.Username, request.Pin, ct);
        return error is null
            ? Result.Success(await SessionFactory.CreateAsync(user!, tokens, store, complexes, ct))
            : Result.Failure<AuthSession>(error);
    }
}

/// <summary>Portería, primer ingreso: cambia el PIN temporal por uno propio.</summary>
public sealed record FirstPinCommand(string Username, string Pin, string NewPin) : IRequest<Result<AuthSession>>;

public sealed class FirstPinValidator : AbstractValidator<FirstPinCommand>
{
    public FirstPinValidator()
    {
        RuleFor(x => x.Username).NotEmpty().WithMessage("Escribe tu usuario");
        RuleFor(x => x.Pin).NotEmpty().WithMessage("Escribe tu PIN");
        RuleFor(x => x.NewPin).Cascade(CascadeMode.Stop)
            .Must(GatePin.IsWellFormed).WithMessage($"Escribe {GatePin.Length} números")
            .Must((x, pin) => pin != x.Pin).WithMessage("Elige uno distinto al temporal")
            .Must(pin => !GatePin.IsWeak(pin)).WithMessage("Es fácil de adivinar. Evita números iguales o seguidos");
    }
}

public sealed class FirstPinHandler(IStaffRepository staff, ITokenService tokens, IRefreshTokenStore store, IResidentialRepository complexes)
    : IRequestHandler<FirstPinCommand, Result<AuthSession>>
{
    public async Task<Result<AuthSession>> Handle(FirstPinCommand request, CancellationToken ct)
    {
        var (user, error) = await PinAccess.CheckAsync(staff, request.Username, request.Pin, ct);
        if (user is null || error != AuthErrors.TemporaryPin) return Result.Failure<AuthSession>(error ?? AuthErrors.InvalidPin);
        await staff.SetOwnPinAsync(user.Id, request.NewPin, ct);
        return Result.Success(await SessionFactory.CreateAsync(user, tokens, store, complexes, ct));
    }
}

internal static class PinAccess
{
    public static async Task<(AuthUser? User, Error? Error)> CheckAsync(IStaffRepository staff, string username, string pin, CancellationToken ct)
    {
        var user = await staff.FindByUsernameAsync(username.Trim().ToLowerInvariant(), ct);
        if (user is null) return (null, AuthErrors.InvalidPin);
        return (user, await staff.CheckPinAsync(user.Id, pin, ct) switch
        {
            PasswordCheck.Success => null,
            PasswordCheck.LockedOut => AuthErrors.PinLockedOut,
            PasswordCheck.Temporary => AuthErrors.TemporaryPin,
            PasswordCheck.TemporaryExpired => AuthErrors.TemporaryPinExpired,
            _ => AuthErrors.InvalidPin,
        });
    }
}
