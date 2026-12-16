using MediatR;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;

namespace Rexi.Application.Auth.Queries;

/// <summary>Perfil de quien ingresó.</summary>
public sealed record GetMeQuery : IRequest<Result<UserProfileDto>>;

public sealed class GetMeHandler(IIdentityService identity, ICurrentUser current, IResidentialRepository complexes) : IRequestHandler<GetMeQuery, Result<UserProfileDto>>
{
    public async Task<Result<UserProfileDto>> Handle(GetMeQuery request, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return Result.Failure<UserProfileDto>(AuthErrors.Unauthenticated);
        var user = await identity.FindByIdAsync(userId, ct);
        return user is { IsActive: true }
            ? Result.Success(await UserProfileDto.BuildAsync(user, complexes, ct))
            : Result.Failure<UserProfileDto>(AuthErrors.Unauthenticated);
    }
}
