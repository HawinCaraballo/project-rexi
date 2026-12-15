using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential.Dtos;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.Application.Residential.Queries;

/// <summary>A0 Mis conjuntos (E01 › CU-1.01.01).</summary>
public sealed record ListMyComplexesQuery : IRequest<Result<IReadOnlyList<ComplexListItemDto>>>;

public sealed class ListMyComplexesHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<ListMyComplexesQuery, Result<IReadOnlyList<ComplexListItemDto>>>
{
    public async Task<Result<IReadOnlyList<ComplexListItemDto>>> Handle(ListMyComplexesQuery request, CancellationToken ct)
    {
        var rows = await repo.ListComplexesAsync(ComplexAccess.ManagerFilter(user), ct);
        IReadOnlyList<ComplexListItemDto> items = rows
            .Select(r => new ComplexListItemDto(r.Id, r.Name, r.City, r.Units, ComplexAccess.StatusOf(r.FeeMethod, r.Units, r.CoefficientSum)))
            .ToList();
        return Result.Success(items);
    }
}

/// <summary>Datos del conjunto, para editarlos (A2 Datos del conjunto).</summary>
public sealed record GetComplexQuery(Guid Id) : IRequest<Result<ComplexDto>>;

public sealed class GetComplexHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<GetComplexQuery, Result<ComplexDto>>
{
    public async Task<Result<ComplexDto>> Handle(GetComplexQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.Id, ct);
        return loaded.IsSuccess ? Result.Success(ComplexDto.From(loaded.Value!)) : Result.Failure<ComplexDto>(loaded.Error!);
    }
}

/// <summary>A2 Estructura: resumen, avisos, torres y unidades de 20 en 20 (E01 › CU-1.01.06 y CU-1.01.08).</summary>
public sealed record GetStructureQuery(Guid ComplexId, Guid? TowerId = null, int Page = 1, int PageSize = 20)
    : IRequest<Result<StructureDto>>;

public sealed class GetStructureHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<GetStructureQuery, Result<StructureDto>>
{
    public async Task<Result<StructureDto>> Handle(GetStructureQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<StructureDto>(loaded.Error!);
        var complex = loaded.Value!;

        var towers = await repo.GetTowersAsync(complex.Id, ct);
        var unitCount = towers.Sum(t => t.Units);
        var sum = await repo.CoefficientSumAsync(complex.Id, null, ct);
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var units = await repo.GetUnitsPageAsync(complex.Id, request.TowerId, page, pageSize, ct);
        var names = towers.ToDictionary(t => t.Id, t => t.Name);

        var warnings = new StructureWarnings(
            CoefficientsUnbalanced: complex.FeeMethod == FeeMethod.Coefficient && unitCount > 0 && !Coefficients.IsBalanced(sum),
            FeeValueMissing: complex.IsFeeValueMissing);

        var last = await repo.GetLastConfirmedAsync(complex.Id, ct);
        var pending = last?.Summary is { PendingErrors: > 0 } s ? new PendingImportDto(last.Id, s.PendingErrors) : null;

        return Result.Success(new StructureDto(
            ComplexDto.From(complex),
            ComplexAccess.StatusOf(complex.FeeMethod, unitCount, sum),
            towers.Select(t => new TowerDto(t.Id, t.Name, t.Floors, t.Units)).ToList(),
            unitCount,
            sum,
            warnings,
            new PagedResult<UnitDto>(
                units.Items.Select(u => UnitDto.From(u, names.GetValueOrDefault(u.TowerId, ""))).ToList(),
                units.Page, units.PageSize, units.TotalCount),
            pending));
    }
}

/// <summary>Una unidad, para el formulario de edición.</summary>
public sealed record GetUnitQuery(Guid UnitId) : IRequest<Result<UnitDto>>;

public sealed class GetUnitHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<GetUnitQuery, Result<UnitDto>>
{
    public async Task<Result<UnitDto>> Handle(GetUnitQuery request, CancellationToken ct)
    {
        var unit = await repo.GetUnitAsync(request.UnitId, ct);
        if (unit is null || (await ComplexAccess.LoadAsync(repo, user, unit.ComplexId, ct)).IsFailure)
            return Result.Failure<UnitDto>(ResidentialErrors.UnitNotFound);
        var tower = await repo.GetTowerAsync(unit.TowerId, ct);
        return Result.Success(UnitDto.From(unit, tower?.Name ?? ""));
    }
}
