using FluentValidation;
using MediatR;
using Rexi.Application.Common;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential.Dtos;
using Rexi.Domain.Residential;
using Unit = Rexi.Domain.Residential.Unit;

namespace Rexi.Application.Residential.Commands;

/// <summary>Campos editables de una unidad (A2 Unidad manual). Los coeficientes van en porcentaje.</summary>
public interface IUnitData
{
    int? Floor { get; }
    decimal? AreaSqm { get; }
    decimal? Coefficient { get; }
    decimal ParkingCoefficient { get; }
    decimal StorageCoefficient { get; }
    int AssignedParking { get; }
    IReadOnlyList<string>? ParkingSlots { get; }
    string? Storage { get; }
    /// <summary>«Guardar de todos modos»: guarda aunque la suma de coeficientes no cuadre.</summary>
    bool ConfirmUnbalanced { get; }
}

/// <summary>
/// Agregar una unidad a mano (E01 › CU-1.01.07). Con <see cref="NewTowerName"/> en vez de <see cref="TowerId"/>,
/// «Torre nueva» crea la torre al guardar.
/// </summary>
public sealed record CreateUnitCommand(
    Guid ComplexId, Guid? TowerId, string? NewTowerName, string Number,
    int? Floor, decimal? AreaSqm, decimal? Coefficient, decimal ParkingCoefficient, decimal StorageCoefficient,
    int AssignedParking, IReadOnlyList<string>? ParkingSlots, string? Storage, bool ConfirmUnbalanced = false)
    : IRequest<Result<UnitDto>>, IUnitData;

/// <summary>Editar una unidad. La torre y el número no cambian: son la llave para volver a importar.</summary>
public sealed record UpdateUnitCommand(
    Guid UnitId, int? Floor, decimal? AreaSqm, decimal? Coefficient, decimal ParkingCoefficient, decimal StorageCoefficient,
    int AssignedParking, IReadOnlyList<string>? ParkingSlots, string? Storage, bool ConfirmUnbalanced = false)
    : IRequest<Result<UnitDto>>, IUnitData;

/// <summary>Reglas de UnidadForm.tsx, con sus textos.</summary>
public static class UnitRules
{
    public static void Apply<T>(AbstractValidator<T> v) where T : IUnitData
    {
        v.RuleFor(x => x.Floor).GreaterThanOrEqualTo(0).WithMessage("Escribe el piso en números");
        v.RuleFor(x => x.AreaSqm).GreaterThan(0).WithMessage("Escribe el área en números, mayor que 0");
        v.RuleFor(x => x.Coefficient).GreaterThan(0).LessThanOrEqualTo(100)
            .WithMessage("Escribe el coeficiente como porcentaje, como 2,8125 %");
        v.RuleFor(x => x.ParkingCoefficient).InclusiveBetween(0, 100).WithMessage("Escríbelo como porcentaje, como 0,5 %");
        v.RuleFor(x => x.StorageCoefficient).InclusiveBetween(0, 100).WithMessage("Escríbelo como porcentaje, como 0,5 %");
        v.RuleFor(x => x.AssignedParking).GreaterThanOrEqualTo(0).WithMessage("Escribe un número entero, 0 si no tiene");
        v.RuleFor(x => x.ParkingSlots)
            .Must((x, slots) => Clean(slots).Count <= x.AssignedParking)
            .WithMessage((x, slots) => $"Escribiste {Clean(slots).Count} parqueaderos y asignaste {x.AssignedParking}");
        v.RuleFor(x => x.Storage).MaximumLength(20);
    }

    public static List<string> Clean(IReadOnlyList<string>? slots) =>
        (slots ?? []).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static void CopyTo(IUnitData d, Unit u)
    {
        u.Floor = d.Floor;
        u.AreaSqm = d.AreaSqm;
        u.Coefficient = d.Coefficient;
        u.ParkingCoefficient = d.ParkingCoefficient;
        u.StorageCoefficient = d.StorageCoefficient;
        u.AssignedParking = d.AssignedParking;
        u.ParkingSlots = Clean(d.ParkingSlots);
        u.Storage = string.IsNullOrWhiteSpace(d.Storage) ? null : d.Storage.Trim();
    }

    /// <summary>Con cuota por coeficiente, el coeficiente es obligatorio; con cuota fija, opcional.</summary>
    public static void RequireCoefficient(Complex complex, IUnitData d)
    {
        if (complex.FeeMethod == FeeMethod.Coefficient && d.Coefficient is null)
            throw new ValidationException(new Dictionary<string, string[]> { ["coefficient"] = ["Escribe el coeficiente, como 2,8125 %"] });
    }

    /// <summary>Si la suma quedaría fuera de 99,99 %–100,01 %, pide confirmar (H10). La cuota fija no valida la suma.</summary>
    public static async Task<Error?> CheckBalanceAsync(IResidentialRepository repo, Complex complex, Unit unit, Guid? exceptUnitId, bool confirmed, CancellationToken ct)
    {
        if (complex.FeeMethod == FeeMethod.Fixed || confirmed) return null;
        var before = await repo.CoefficientSumAsync(complex.Id, exceptUnitId, ct);
        var after = before + unit.TotalCoefficient;
        return Coefficients.IsBalanced(after) ? null : ResidentialErrors.Unbalanced(after);
    }
}

public sealed class CreateUnitValidator : AbstractValidator<CreateUnitCommand>
{
    public CreateUnitValidator()
    {
        UnitRules.Apply(this);
        RuleFor(x => x.Number).NotEmpty().WithMessage("Escribe el número de la unidad").MaximumLength(20);
        RuleFor(x => x.NewTowerName).NotEmpty().When(x => x.TowerId is null).WithMessage("Escribe el nombre de la torre");
        RuleFor(x => x.NewTowerName).MaximumLength(100);
    }
}

public sealed class UpdateUnitValidator : AbstractValidator<UpdateUnitCommand>
{
    public UpdateUnitValidator() => UnitRules.Apply(this);
}

public sealed class CreateUnitHandler(IResidentialRepository repo, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<CreateUnitCommand, Result<UnitDto>>
{
    public async Task<Result<UnitDto>> Handle(CreateUnitCommand request, CancellationToken ct)
    {
        var loaded = await ComplexAccess.LoadAsync(repo, user, request.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<UnitDto>(loaded.Error!);
        var complex = loaded.Value!;
        UnitRules.RequireCoefficient(complex, request);

        var number = request.Number.Trim();
        Tower? tower;
        if (request.TowerId is { } towerId)
        {
            tower = await repo.GetTowerAsync(towerId, ct);
            if (tower is null || tower.ComplexId != complex.Id)
                throw new ValidationException(new Dictionary<string, string[]> { ["towerId"] = ["Elige la torre"] });
        }
        else
        {
            var name = request.NewTowerName!.Trim();
            tower = await repo.FindTowerByNameAsync(complex.Id, name, ct);
            if (tower is null)
            {
                tower = new Tower { ComplexId = complex.Id, Name = name, CreatedAt = clock.GetUtcNow() };
                repo.AddTower(tower);
            }
        }

        if (await repo.UnitExistsAsync(tower.Id, number, ct))
            throw new ValidationException(new Dictionary<string, string[]> { ["number"] = [$"La unidad {number} ya existe en la {tower.Name}"] });

        var unit = new Unit { ComplexId = complex.Id, TowerId = tower.Id, Number = number };
        UnitRules.CopyTo(request, unit);
        if (unit.Floor is { } floor && floor > tower.Floors) tower.Floors = floor;

        var unbalanced = await UnitRules.CheckBalanceAsync(repo, complex, unit, null, request.ConfirmUnbalanced, ct);
        if (unbalanced is not null) return Result.Failure<UnitDto>(unbalanced);

        repo.AddUnit(unit);
        await repo.SaveChangesAsync(ct);
        return Result.Success(UnitDto.From(unit, tower.Name));
    }
}

public sealed class UpdateUnitHandler(IResidentialRepository repo, ICurrentUser user)
    : IRequestHandler<UpdateUnitCommand, Result<UnitDto>>
{
    public async Task<Result<UnitDto>> Handle(UpdateUnitCommand request, CancellationToken ct)
    {
        var unit = await repo.GetUnitAsync(request.UnitId, ct);
        if (unit is null) return Result.Failure<UnitDto>(ResidentialErrors.UnitNotFound);
        var loaded = await ComplexAccess.LoadAsync(repo, user, unit.ComplexId, ct);
        if (loaded.IsFailure) return Result.Failure<UnitDto>(ResidentialErrors.UnitNotFound);
        var complex = loaded.Value!;
        UnitRules.RequireCoefficient(complex, request);

        UnitRules.CopyTo(request, unit);
        var unbalanced = await UnitRules.CheckBalanceAsync(repo, complex, unit, unit.Id, request.ConfirmUnbalanced, ct);
        if (unbalanced is not null) return Result.Failure<UnitDto>(unbalanced);

        var tower = (await repo.GetTowerAsync(unit.TowerId, ct))!;
        if (unit.Floor is { } floor && floor > tower.Floors) tower.Floors = floor;
        await repo.SaveChangesAsync(ct);
        return Result.Success(UnitDto.From(unit, tower.Name));
    }
}
