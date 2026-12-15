using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Rexi.Application.Auth.Dtos;
using Rexi.Infrastructure.Identity;

namespace Rexi.UnitTests.Identity;

public class TokenServiceTests
{
    [Fact]
    public void El_token_lleva_usuario_rol_y_conjunto()
    {
        var options = Options.Create(new JwtOptions { Secret = new string('k', 48), ExpiresInMinutes = 15 });
        var user = new AuthUser(Guid.NewGuid(), "porteria@ejemplo.test", "Jorge Pertuz", "Guard", Guid.NewGuid(), true);

        var token = new TokenService(options, TimeProvider.System).CreateAccessToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.Token);

        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal("Guard", jwt.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal(user.ComplexId.ToString(), jwt.Claims.Single(c => c.Type == RexiClaims.ComplexId).Value);
        Assert.InRange(token.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));
    }

    [Fact]
    public void Un_secreto_corto_no_se_acepta()
    {
        var options = Options.Create(new JwtOptions { Secret = "corto" });
        var user = new AuthUser(Guid.NewGuid(), "a@ejemplo.test", "A", "Admin", null, true);
        Assert.Throws<InvalidOperationException>(() => new TokenService(options, TimeProvider.System).CreateAccessToken(user));
    }
}
