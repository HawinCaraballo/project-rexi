using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Enums;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential;

/// <summary>
/// La plataforma (SuperAdmin) ve todos los conjuntos; la administradora, solo los que administra.
/// Un conjunto ajeno responde «no encontrado» para no revelar que existe.
/// </summary>
public static class ComplexAccess
{
    public static Guid? ManagerFilter(ICurrentUser user) => user.Role == Roles.SuperAdmin ? null : user.UserId;

    public static async Task<Result<Complex>> LoadAsync(IResidentialRepository repo, ICurrentUser user, Guid complexId, CancellationToken ct)
    {
        var complex = await repo.GetComplexAsync(complexId, ct);
        if (complex is null) return Result.Failure<Complex>(ResidentialErrors.ComplexNotFound);
        if (user.Role == Roles.SuperAdmin) return Result.Success(complex);
        if (user.UserId is { } id && await repo.IsManagerAsync(complexId, id, ct)) return Result.Success(complex);
        return Result.Failure<Complex>(ResidentialErrors.ComplexNotFound);
    }

    public static StructureStatus StatusOf(FeeMethod method, int units, decimal sum) =>
        units == 0 ? StructureStatus.Empty
        : method == FeeMethod.Fixed || Coefficients.IsBalanced(sum) ? StructureStatus.Ready
        : StructureStatus.Unbalanced;
}
