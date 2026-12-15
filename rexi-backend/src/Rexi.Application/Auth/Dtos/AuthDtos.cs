namespace Rexi.Application.Auth.Dtos;

/// <summary>Usuario autenticable, sin datos de contraseña.</summary>
public sealed record AuthUser(Guid Id, string Email, string FullName, string Role, Guid? ComplexId, bool IsActive);

/// <summary>Perfil que recibe el frontend. Coincide con <c>UserProfile</c> de rexi-frontend (src/store/authStore.ts).</summary>
public sealed record UserProfileDto(Guid Id, string FullName, string Email, string Role, Guid? ComplexId, IReadOnlyList<Guid> UnitIds)
{
    public static UserProfileDto From(AuthUser u) => new(u.Id, u.FullName, u.Email, u.Role, u.ComplexId, []);
}

/// <summary>Sesión emitida. El token de refresco viaja en una cookie httpOnly, no en el cuerpo.</summary>
public sealed record AuthSession(string AccessToken, DateTimeOffset ExpiresAt, string RefreshToken, UserProfileDto User);
