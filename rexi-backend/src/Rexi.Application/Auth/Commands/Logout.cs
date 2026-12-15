using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Application.Auth.Commands;

/// <summary>Cierra la sesión revocando el token de refresco.</summary>
public sealed record LogoutCommand(string? RefreshToken) : IRequest<Result>;

public sealed class LogoutHandler(IRefreshTokenStore store) : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken)) await store.RevokeAsync(request.RefreshToken, ct);
        return Result.Success();
    }
}
