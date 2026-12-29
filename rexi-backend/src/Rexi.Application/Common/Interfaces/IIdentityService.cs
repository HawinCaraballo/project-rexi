using Rexi.Application.Auth.Dtos;

namespace Rexi.Application.Common.Interfaces;

public enum PasswordCheck
{
    Success,
    Invalid,
    LockedOut,
    Inactive,
    /// <summary>Coincide, pero es temporal: hay que cambiarla antes de tener sesión.</summary>
    Temporary,
    /// <summary>Coincide, pero la temporal ya venció.</summary>
    TemporaryExpired,
}

/// <summary>Usuarios y contraseñas. Lo implementa Infrastructure con ASP.NET Core Identity.</summary>
public interface IIdentityService
{
    Task<AuthUser?> FindByEmailAsync(string email, CancellationToken ct);
    Task<AuthUser?> FindByIdAsync(Guid userId, CancellationToken ct);
    /// <summary>Revisa la contraseña y aplica el bloqueo tras intentos fallidos.</summary>
    Task<PasswordCheck> CheckPasswordAsync(Guid userId, string password, CancellationToken ct);
    Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken ct);
    /// <summary>Devuelve los errores; vacío si se cambió.</summary>
    Task<IReadOnlyList<string>> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken ct);
    Task<IReadOnlyList<string>> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct);
    /// <summary>Cambia la contraseña temporal por la propia. Antes se revisa con <see cref="CheckPasswordAsync"/>.</summary>
    Task<IReadOnlyList<string>> SetOwnPasswordAsync(Guid userId, string newPassword, CancellationToken ct);
    /// <summary>Cambia el nombre y el correo de ingreso. Devuelve los códigos de error de Identity; vacío si se guardó.</summary>
    Task<IReadOnlyList<string>> UpdateProfileAsync(Guid userId, string fullName, string email, CancellationToken ct);
    /// <summary>Crea la cuenta del residente al activar (E06 › CU-1.06.04). Devuelve el id, o los errores.</summary>
    Task<(Guid? Id, IReadOnlyList<string> Errors)> CreateUserAsync(string email, string fullName, string role, Guid complexId, string password, CancellationToken ct);
}
