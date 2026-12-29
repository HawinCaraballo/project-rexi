using Rexi.Application.Auth.Dtos;

namespace Rexi.Application.Common.Interfaces;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>Emite el token de acceso (JWT).</summary>
public interface ITokenService
{
    AccessToken CreateAccessToken(AuthUser user);
}

public sealed record RefreshRotation(Guid UserId, string NewToken);

/// <summary>Tokens de refresco: se guardan con hash, se rotan en cada uso y se revocan al salir.</summary>
public interface IRefreshTokenStore
{
    Task<string> IssueAsync(Guid userId, CancellationToken ct);
    /// <summary>
    /// Revoca el token y emite uno nuevo. Devuelve null si no existe, venció o ya estaba revocado;
    /// en este último caso revoca toda la familia del usuario (reutilización de un token robado).
    /// </summary>
    Task<RefreshRotation?> RotateAsync(string token, CancellationToken ct);
    Task RevokeAsync(string token, CancellationToken ct);
    /// <summary>Cierra todas las sesiones del usuario.</summary>
    Task RevokeAllAsync(Guid userId, CancellationToken ct);
}
