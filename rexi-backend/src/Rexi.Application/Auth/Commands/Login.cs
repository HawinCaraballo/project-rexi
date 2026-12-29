using FluentValidation;
using MediatR;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;

namespace Rexi.Application.Auth.Commands;

/// <summary>Ingresar con correo y contraseña (E06 › CU-1.06.05).</summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<Result<AuthSession>>;

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Escribe tu correo.")
            .EmailAddress().WithMessage("Escribe un correo válido, por ejemplo nombre@correo.com.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Escribe tu contraseña.");
    }
}

public sealed class LoginHandler(IIdentityService identity, ITokenService tokens, IRefreshTokenStore refreshTokens, IResidentialRepository complexes)
    : IRequestHandler<LoginCommand, Result<AuthSession>>
{
    public async Task<Result<AuthSession>> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await identity.FindByEmailAsync(request.Email.Trim(), ct);
        if (user is null) return Result.Failure<AuthSession>(AuthErrors.InvalidCredentials);

        var check = await identity.CheckPasswordAsync(user.Id, request.Password, ct);
        return check switch
        {
            PasswordCheck.Success => Result.Success(await SessionFactory.CreateAsync(user, tokens, refreshTokens, complexes, ct)),
            PasswordCheck.LockedOut => Result.Failure<AuthSession>(AuthErrors.LockedOut),
            PasswordCheck.Temporary => Result.Failure<AuthSession>(AuthErrors.TemporaryPassword),
            PasswordCheck.TemporaryExpired => Result.Failure<AuthSession>(AuthErrors.TemporaryPasswordExpired),
            _ => Result.Failure<AuthSession>(AuthErrors.InvalidCredentials),
        };
    }
}

internal static class SessionFactory
{
    public static async Task<AuthSession> CreateAsync(
        AuthUser user, ITokenService tokens, IRefreshTokenStore store, IResidentialRepository complexes, CancellationToken ct)
    {
        var access = tokens.CreateAccessToken(user);
        var refresh = await store.IssueAsync(user.Id, ct);
        return new AuthSession(access.Token, access.ExpiresAt, refresh, await UserProfileDto.BuildAsync(user, complexes, ct));
    }
}
