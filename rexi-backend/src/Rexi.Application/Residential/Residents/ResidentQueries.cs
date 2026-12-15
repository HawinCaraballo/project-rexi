using System.Globalization;
using System.Text;
using MediatR;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Finance;
using Rexi.Domain.Residential;

namespace Rexi.Application.Residential.Residents;

internal static class ResidentText
{
    /// <summary>Minúsculas y sin tildes, para buscar «Agamez» o «agámez» por igual.</summary>
    public static string Fold(string s)
    {
        var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    public static Dictionary<Guid, string> Labels(IReadOnlyList<ResidentUnitRow> units) => units.ToDictionary(u => u.Id, u => u.Label);
}

/// <summary>CU-1.06.01: directorio con búsqueda por nombre, unidad o documento, filtro por cuenta, orden y 20 por página.</summary>
public sealed record ListResidentsQuery(Guid ComplexId, string? Q, AccountFilter Account, ResidentSort Sort, bool Descending, int Page, int PageSize)
    : IRequest<Result<PagedResult<ResidentRowDto>>>;

public sealed class ListResidentsHandler(IResidentialRepository repo, IResidentRepository residents, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<ListResidentsQuery, Result<PagedResult<ResidentRowDto>>>
{
    public async Task<Result<PagedResult<ResidentRowDto>>> Handle(ListResidentsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<PagedResult<ResidentRowDto>>(loaded.Error!);
        var now = clock.GetUtcNow();
        var labels = ResidentText.Labels(await residents.UnitsAsync(request.ComplexId, ct));
        var q = ResidentText.Fold(request.Q?.Trim() ?? "");
        var rows = (await residents.ListAsync(request.ComplexId, ct))
            .Select(r => new ResidentRowDto(r.Id, r.FullName, ResidentRules.View(r, now), r.UnitId, labels.GetValueOrDefault(r.UnitId, ""), r.Relation, r.Document))
            .Where(r => ResidentRules.Matches(request.Account, r.Account))
            .Where(r => q.Length == 0 || ResidentText.Fold($"{r.Name} {r.Unit} {r.Document}").Contains(q))
            .ToList();
        // Por unidad, el propietario va antes que su arrendatario.
        IEnumerable<ResidentRowDto> sorted = request.Sort == ResidentSort.Unit
            ? rows.OrderBy(r => r.Unit, StringComparer.Ordinal).ThenBy(r => r.Relation)
            : rows.OrderBy(r => ResidentText.Fold(r.Name), StringComparer.Ordinal);
        var list = (request.Descending ? sorted.Reverse() : sorted).ToList();
        var size = Math.Clamp(request.PageSize, 1, 100);
        var page = Math.Max(1, request.Page);
        return Result.Success(new PagedResult<ResidentRowDto>(list.Skip((page - 1) * size).Take(size).ToList(), page, size, list.Count));
    }
}

/// <summary>Unidades para «Nuevo propietario», con el propietario de hoy.</summary>
public sealed record ListResidentUnitsQuery(Guid ComplexId) : IRequest<Result<IReadOnlyList<ResidentUnitOptionDto>>>;

public sealed class ListResidentUnitsHandler(IResidentialRepository repo, IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<ListResidentUnitsQuery, Result<IReadOnlyList<ResidentUnitOptionDto>>>
{
    public async Task<Result<IReadOnlyList<ResidentUnitOptionDto>>> Handle(ListResidentUnitsQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<IReadOnlyList<ResidentUnitOptionDto>>(loaded.Error!);
        var owners = (await residents.ListAsync(request.ComplexId, ct))
            .Where(r => r.Relation == ResidentRelation.Owner && r.Account != ResidentAccount.Retired)
            .GroupBy(r => r.UnitId).ToDictionary(g => g.Key, g => g.First().FullName);
        IReadOnlyList<ResidentUnitOptionDto> units = (await residents.UnitsAsync(request.ComplexId, ct))
            .Select(u => new ResidentUnitOptionDto(u.Id, u.Label, owners.GetValueOrDefault(u.Id))).ToList();
        return Result.Success(units);
    }
}

/// <summary>CU-1.06.02-05: ¿el correo ya es de un residente del conjunto?</summary>
public sealed record FindResidentByEmailQuery(Guid ComplexId, string Email) : IRequest<Result<ResidentMatchDto?>>;

public sealed class FindResidentByEmailHandler(IResidentialRepository repo, IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<FindResidentByEmailQuery, Result<ResidentMatchDto?>>
{
    public async Task<Result<ResidentMatchDto?>> Handle(FindResidentByEmailQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ResidentMatchDto?>(loaded.Error!);
        var email = ResidentRules.NormalEmail(request.Email);
        // La primera unidad que se le registró: «Es Camila Herazo Díaz, de A-103».
        var r = (await residents.ListAsync(request.ComplexId, ct)).OrderBy(x => x.CreatedAt).FirstOrDefault(x => x.Email == email && x.Account != ResidentAccount.Retired);
        if (r is null) return Result.Success<ResidentMatchDto?>(null);
        var labels = ResidentText.Labels(await residents.UnitsAsync(request.ComplexId, ct));
        return Result.Success<ResidentMatchDto?>(new ResidentMatchDto(r.Id, r.FullName, labels.GetValueOrDefault(r.UnitId, "")));
    }
}

/// <summary>CU-1.06.03: ficha con la cuenta, la unidad, quién más vive ahí, vehículos, visitantes y saldo.</summary>
public sealed record GetResidentQuery(Guid ComplexId, Guid Id) : IRequest<Result<ResidentDetailDto>>;

public sealed class GetResidentHandler(IResidentialRepository repo, IResidentRepository residents, IFinanceRepository finance, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<GetResidentQuery, Result<ResidentDetailDto>>
{
    public async Task<Result<ResidentDetailDto>> Handle(GetResidentQuery request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<ResidentDetailDto>(loaded.Error!);
        var r = await residents.GetAsync(request.Id, ct);
        if (r is null || r.ComplexId != request.ComplexId) return Result.Failure<ResidentDetailDto>(ResidentErrors.NotFound);
        return Result.Success(await ResidentDetail.BuildAsync(r, residents, finance, clock.GetUtcNow(), ct));
    }
}

internal static class ResidentDetail
{
    public static async Task<ResidentDetailDto> BuildAsync(Resident r, IResidentRepository residents, IFinanceRepository finance, DateTimeOffset now, CancellationToken ct)
    {
        var labels = ResidentText.Labels(await residents.UnitsAsync(r.ComplexId, ct));
        var all = await residents.ListAsync(r.ComplexId, ct);
        var key = ResidentRules.PersonKey(r.Document);
        var housemates = all.Where(x => x.UnitId == r.UnitId && x.Id != r.Id && x.Account != ResidentAccount.Retired)
            .OrderBy(x => x.Relation).ThenBy(x => x.FullName)
            .Select(x => new ResidentPersonDto(x.Id, x.FullName, x.Relation)).ToList();
        var others = all.Where(x => x.Id != r.Id && x.Relation == ResidentRelation.Owner && x.Account != ResidentAccount.Retired && ResidentRules.PersonKey(x.Document) == key)
            .Select(x => labels.GetValueOrDefault(x.UnitId, "")).Order(StringComparer.Ordinal).ToList();
        // «Lo registró»: el propietario de la unidad, para el arrendatario. *Supuesto:* el primero activo.
        var owner = r.Relation == ResidentRelation.Tenant
            ? all.FirstOrDefault(x => x.UnitId == r.UnitId && x.Relation == ResidentRelation.Owner && x.Account != ResidentAccount.Retired)?.FullName
            : null;
        var family = (await residents.FamilyAsync(r.UnitId, ct)).Select(m => new ResidentFamilyDto(m.FullName, m.Document)).ToList();
        var vehicles = (await residents.VehiclesAsync(r.UnitId, ct)).Select(v => new ResidentVehicleDto(v.Id, v.Plate, v.Status)).ToList();
        var visitors = (await residents.VisitsAsync(r.UnitId, ct)).Where(v => v.CancelledAt is null)
            .OrderByDescending(v => v.StartsAt).Take(10)
            .Select(v => new ResidentVisitorDto(v.Id, v.VisitorName, v.Kind, v.StartsAt)).ToList();
        var account = AccountBuilder.Build(r.UnitId, "", "", r.Relation,
            await finance.GetSentFeesForUnitAsync(r.UnitId, ct), await finance.GetAllPaymentsForUnitAsync(r.UnitId, ct), ColombiaDate.Of(now));
        return new ResidentDetailDto(
            r.Id, r.FullName, r.Relation, r.UnitId, labels.GetValueOrDefault(r.UnitId, ""), r.Document, r.Phone, r.Email, r.LivesInUnit,
            ResidentRules.View(r, now), r.AccountAt, r.InviteExpiresAt, r.NoAccountReason, r.ContractEnd, owner,
            housemates, others, family, vehicles, visitors, account.BalanceDue, account.OverdueCount);
    }
}
