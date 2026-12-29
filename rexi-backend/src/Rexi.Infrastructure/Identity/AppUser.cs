using Microsoft.AspNetCore.Identity;

namespace Rexi.Infrastructure.Identity;

/// <summary>Usuario de ASP.NET Core Identity con los datos que necesita Rexi.</summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public AppUser() => Id = Guid.CreateVersion7();

    public string FullName { get; set; } = "";
    /// <summary>Conjunto activo. Null para SuperAdmin.</summary>
    public Guid? ComplexId { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Con valor, la contraseña la puso la administración: vence en esa fecha y se cambia al ingresar.</summary>
    public DateTimeOffset? TemporaryPasswordExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class AppRole : IdentityRole<Guid>
{
    public AppRole() => Id = Guid.CreateVersion7();
    public AppRole(string name) : this() => Name = name;
}

/// <summary>Token de refresco. Solo se guarda el hash SHA-256; el valor viaja en una cookie httpOnly.</summary>
public sealed class RefreshToken
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid UserId { get; init; }
    public string TokenHash { get; init; } = "";
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RevokedAt { get; set; }
    /// <summary>Hash del token que lo reemplazó al rotar.</summary>
    public string? ReplacedByHash { get; set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;
}
