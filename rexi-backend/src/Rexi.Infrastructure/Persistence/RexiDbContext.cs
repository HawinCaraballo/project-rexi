using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Rexi.Infrastructure.Identity;

namespace Rexi.Infrastructure.Persistence;

/// <summary>
/// Un esquema de PostgreSQL por módulo (docs/architecture/database.md). Esta entrega crea `identity`;
/// los demás (residential, people, finance, security, facilities, communication…) llegan con su módulo.
/// Tablas y columnas en snake_case.
/// </summary>
public sealed class RexiDbContext(DbContextOptions<RexiDbContext> options)
    : IdentityDbContext<AppUser, AppRole, Guid>(options)
{
    public const string IdentitySchema = "identity";

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(b =>
        {
            b.ToTable("users", IdentitySchema);
            b.Property(u => u.FullName).HasMaxLength(200).IsRequired();
        });
        builder.Entity<AppRole>().ToTable("roles", IdentitySchema);
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles", IdentitySchema);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims", IdentitySchema);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins", IdentitySchema);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens", IdentitySchema);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims", IdentitySchema);

        builder.Entity<RefreshToken>(b =>
        {
            b.ToTable("refresh_tokens", IdentitySchema);
            b.HasKey(t => t.Id);
            b.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
            b.Property(t => t.ReplacedByHash).HasMaxLength(128);
            b.HasIndex(t => t.TokenHash).IsUnique();
            b.HasIndex(t => t.UserId);
            b.HasOne<AppUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
