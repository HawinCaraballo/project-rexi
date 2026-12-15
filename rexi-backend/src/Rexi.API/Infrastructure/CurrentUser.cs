using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Rexi.Application.Common.Interfaces;
using Rexi.Infrastructure.Identity;

namespace Rexi.API.Infrastructure;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);
    public Guid? ComplexId => Guid.TryParse(Principal?.FindFirstValue(RexiClaims.ComplexId), out var id) ? id : null;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;
}
