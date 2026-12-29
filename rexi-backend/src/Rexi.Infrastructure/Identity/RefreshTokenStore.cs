using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Rexi.Application.Common.Interfaces;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Identity;

public sealed class RefreshTokenStore(RexiDbContext db, IOptions<JwtOptions> options, TimeProvider clock) : IRefreshTokenStore
{
    public async Task<string> IssueAsync(Guid userId, CancellationToken ct)
    {
        var (raw, entity) = Create(userId);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(ct);
        return raw;
    }

    public async Task<RefreshRotation?> RotateAsync(string token, CancellationToken ct)
    {
        var hash = Hash(token);
        var current = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (current is null) return null;

        var now = clock.GetUtcNow();
        if (current.RevokedAt is not null)
        {
            // Reutilizar un token ya rotado indica robo: se cierran todas las sesiones del usuario.
            await db.RefreshTokens
                .Where(t => t.UserId == current.UserId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
            return null;
        }
        if (!current.IsActive(now)) return null;

        var (raw, next) = Create(current.UserId);
        current.RevokedAt = now;
        current.ReplacedByHash = next.TokenHash;
        db.RefreshTokens.Add(next);
        await db.SaveChangesAsync(ct);
        return new RefreshRotation(current.UserId, raw);
    }

    public async Task RevokeAsync(string token, CancellationToken ct)
    {
        var hash = Hash(token);
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }

    public async Task RevokeAllAsync(Guid userId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }

    private (string Raw, RefreshToken Entity) Create(Guid userId)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var now = clock.GetUtcNow();
        return (raw, new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(raw),
            CreatedAt = now,
            ExpiresAt = now.AddDays(options.Value.RefreshExpiresInDays),
        });
    }

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
