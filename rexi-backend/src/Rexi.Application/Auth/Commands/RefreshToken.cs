using MediatR;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;

namespace Rexi.Application.Auth.Commands;

/// <summary>Renueva la sesión: revoca el token de refresco usado y emite otro.</summary>
public sealed record RefreshTokenCommand(string? RefreshToken) : IRequest<Result<AuthSession>>;

public sealed class RefreshTokenHandler(IIdentityService identity, ITokenService tokens, IRefreshTokenStore store, IResidentialRepository complexes)
    : IRequestHandler<RefreshTokenCommand, Result<AuthSession>>
{
    public async Task<Result<AuthSession>> Handle(RefreshTokenCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return Result.Failure<AuthSession>(AuthErrors.InvalidRefreshToken);

        var rotation = await store.RotateAsync(request.RefreshToken, ct);
        if (rotation is null) return Result.Failure<AuthSession>(AuthErrors.InvalidRefreshToken);

        var user = await identity.FindByIdAsync(rotation.UserId, ct);
        if (user is null || !user.IsActive)
        {
            await store.RevokeAsync(rotation.NewToken, ct);
            return Result.Failure<AuthSession>(AuthErrors.InvalidRefreshToken);
        }

        var access = tokens.CreateAccessToken(user);
        return Result.Success(new AuthSession(access.Token, access.ExpiresAt, rotation.NewToken, await UserProfileDto.BuildAsync(user, complexes, ct)));
    }
}
