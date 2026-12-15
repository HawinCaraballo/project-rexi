using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Identity;

public static class RexiClaims
{
    public const string ComplexId = "complex_id";
}

public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _opt = options.Value;

    public AccessToken CreateAccessToken(AuthUser user)
    {
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(_opt.ExpiresInMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
        };
        if (user.ComplexId is { } complexId) claims.Add(new Claim(RexiClaims.ComplexId, complexId.ToString()));

        var credentials = new SigningCredentials(SigningKey(_opt), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_opt.Issuer, _opt.Audience, claims, now.UtcDateTime, expires.UtcDateTime, credentials);
        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public static SymmetricSecurityKey SigningKey(JwtOptions opt)
    {
        var bytes = Encoding.UTF8.GetBytes(opt.Secret);
        if (bytes.Length < 32) throw new InvalidOperationException("Jwt:Secret debe tener al menos 32 bytes.");
        return new SymmetricSecurityKey(bytes);
    }
}
