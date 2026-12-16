using Rexi.Application.Residential;

namespace Rexi.Application.Auth.Dtos;

/// <summary>Usuario autenticable, sin datos de contraseña.</summary>
public sealed record AuthUser(Guid Id, string Email, string FullName, string Role, Guid? ComplexId, bool IsActive);

/// <summary>
/// Perfil que recibe el frontend. Coincide con <c>UserProfile</c> de rexi-frontend (src/store/authStore.ts).
/// <c>ComplexName</c> es el nombre del conjunto del perfil, para la cabecera.
/// </summary>
public sealed record UserProfileDto(Guid Id, string FullName, string Email, string Role, Guid? ComplexId, IReadOnlyList<Guid> UnitIds, string? ComplexName = null)
{
    public static UserProfileDto From(AuthUser u) => new(u.Id, u.FullName, u.Email, u.Role, u.ComplexId, []);

    /// <summary>El perfil con el nombre de su conjunto.</summary>
    public static async Task<UserProfileDto> BuildAsync(AuthUser u, IResidentialRepository complexes, CancellationToken ct) =>
        From(u) with { ComplexName = u.ComplexId is { } id ? (await complexes.GetComplexAsync(id, ct))?.Name : null };
}

/// <summary>Sesión emitida. El token de refresco viaja en una cookie httpOnly, no en el cuerpo.</summary>
public sealed record AuthSession(string AccessToken, DateTimeOffset ExpiresAt, string RefreshToken, UserProfileDto User);
