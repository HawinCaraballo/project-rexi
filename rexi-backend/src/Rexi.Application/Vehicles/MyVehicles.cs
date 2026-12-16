using Rexi.Application.Residential.Residents;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Application.Residential;
using Rexi.Application.Rules;
using Rexi.Domain.Vehicles;

namespace Rexi.Application.Vehicles;

public static class VehicleErrors
{
    public static readonly Error NoUnit = new(ErrorKind.NotFound, "Aún no tienes una unidad vinculada.");
    public static readonly Error NotLiving = new(ErrorKind.Forbidden, "Solo quien vive en la unidad registra vehículos");
    public static readonly Error NotFound = new(ErrorKind.NotFound, "No encontramos ese vehículo.");
    public static readonly Error RepeatedPlate = new(ErrorKind.Conflict, "Ya registraste esta placa",
        Extensions: new Dictionary<string, object?> { ["field"] = "plate" });
    public static readonly Error CannotWithdraw = new(ErrorKind.Conflict, "Solo se retira una solicitud por aprobar.");
    public static readonly Error CannotDeactivate = new(ErrorKind.Conflict, "Solo se da de baja un vehículo aprobado.");
}

/// <summary>
/// La unidad del residente y si puede registrar vehículos. El propietario que no vive no registra (F6, CU-1.06.12);
/// hoy el vínculo no dice si el propietario vive en la unidad (*Dato pendiente* de E06), así que todos registran.
/// </summary>
internal static class VehicleResidency
{
    public static async Task<ResidencyRow?> LoadAsync(IResidentialRepository repo, ICurrentUser user, CancellationToken ct) =>
        user.UserId is { } id ? await repo.GetResidencyAsync(id, ct) : null;
}

/// <summary>CU-1.03.02: vehículos de la unidad del residente, lo más reciente arriba.</summary>
public sealed record GetMyVehiclesQuery : IRequest<Result<MyVehiclesDto>>;

public sealed class GetMyVehiclesHandler(IResidentialRepository repo, IVehicleRepository vehicles, IResidentRepository residents, ICurrentUser user)
    : IRequestHandler<GetMyVehiclesQuery, Result<MyVehiclesDto>>
{
    public async Task<Result<MyVehiclesDto>> Handle(GetMyVehiclesQuery request, CancellationToken ct)
    {
        var home = await VehicleResidency.LoadAsync(repo, user, ct);
        if (home is null) return Result.Failure<MyVehiclesDto>(VehicleErrors.NoUnit);
        if (!await ResidentRole.LivesThereAsync(residents, user.UserId!.Value, home.UnitId, ct)) return Result.Failure<MyVehiclesDto>(VehicleErrors.NotLiving);
        var list = await vehicles.GetForUnitAsync(home.UnitId, ct);
        return Result.Success(new MyVehiclesDto(home.TowerName, home.Number, list.Select(v => v.ToDto()).ToList()));
    }
}

/// <summary>
/// CU-1.03.01: el residente registra un vehículo con la foto de la tarjeta; queda por aprobar con sus alertas.
/// La mora no lo afecta (CU-1.03.01-08). El aviso a la administradora es *Dato pendiente* (se registra en el log).
/// </summary>
public sealed record RegisterVehicleCommand(
    VehicleType? Type, string? Plate, string? Brand, string? Color, bool OtherFormat,
    Stream? Card, string? CardExtension, string? CardFileName, string? CardContentType) : IRequest<Result<VehicleDto>>;

public sealed class RegisterVehicleValidator : AbstractValidator<RegisterVehicleCommand>
{
    public RegisterVehicleValidator()
    {
        RuleFor(x => x.Type).NotNull().WithMessage("Elige el tipo");
        RuleFor(x => Vehicle.CleanPlate(x.Plate)).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe la placa")
            .MaximumLength(10).WithMessage("La placa puede tener hasta 10 caracteres")
            .Must((x, plate) => x.OtherFormat || x.Type is null || Vehicle.IsValidPlate(x.Type.Value, plate))
            .WithMessage(x => x.Type == VehicleType.Car
                ? "Escríbela como ABC123: tres letras y tres números"
                : "Escríbela como ABC12D: tres letras y dos números y una letra")
            .OverridePropertyName("plate");
        RuleFor(x => x.Brand).NotEmpty().WithMessage("Escribe la marca").MaximumLength(40);
        RuleFor(x => x.Color).NotEmpty().WithMessage("Escribe el color").MaximumLength(30);
        RuleFor(x => x.Card).NotNull().WithMessage("Sube la foto de la tarjeta de propiedad").OverridePropertyName("card");
    }
}

public sealed class RegisterVehicleHandler(
    IResidentialRepository repo, IVehicleRepository vehicles, IResidentRepository residents, IStorageService storage, IRuleRepository rules, ICurrentUser user, TimeProvider clock, ILogger<RegisterVehicleHandler> log)
    : IRequestHandler<RegisterVehicleCommand, Result<VehicleDto>>
{
    public async Task<Result<VehicleDto>> Handle(RegisterVehicleCommand request, CancellationToken ct)
    {
        var home = await VehicleResidency.LoadAsync(repo, user, ct);
        if (home is null) return Result.Failure<VehicleDto>(VehicleErrors.NoUnit);
        if (!await ResidentRole.LivesThereAsync(residents, user.UserId!.Value, home.UnitId, ct)) return Result.Failure<VehicleDto>(VehicleErrors.NotLiving);
        var plate = Vehicle.CleanPlate(request.Plate);
        var active = await vehicles.GetActiveForComplexAsync(home.ComplexId, ct);
        // No se repite una placa activa en la misma unidad, aunque llegue sin pasar por el formulario.
        if (active.Any(v => v.UnitId == home.UnitId && v.Plate == plate)) return Result.Failure<VehicleDto>(VehicleErrors.RepeatedPlate);

        var unit = await repo.GetUnitAsync(home.UnitId, ct);
        var now = clock.GetUtcNow();
        var key = await storage.SaveAsync(request.Card!, $"tarjetas/{home.ComplexId}", request.CardExtension!, ct);
        var vehicle = new Vehicle
        {
            ComplexId = home.ComplexId,
            UnitId = home.UnitId,
            ResidentUserId = user.UserId!.Value,
            Type = request.Type!.Value,
            Plate = plate,
            Brand = request.Brand!.Trim(),
            Color = request.Color!.Trim(),
            OtherFormat = request.OtherFormat,
            CardKey = key,
            CardFileName = request.CardFileName,
            CardContentType = request.CardContentType,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = user.UserId,
        };
        vehicle.Alerts = VehicleAlerts.For(vehicle, unit?.AssignedParking ?? 0, active, (await RuleSet.LoadAsync(rules, home.ComplexId, ct)).VehicleAlert);
        vehicles.Add(vehicle);
        await vehicles.SaveChangesAsync(ct);
        log.LogInformation("Vehículo {Vehicle} por aprobar: aviso a la administradora pendiente", vehicle.Id);
        return Result.Success(vehicle.ToDto());
    }
}

/// <summary>
/// CU-1.03.03 y .04: corregir un rechazado o editar un aprobado (o uno por aprobar, como en el prototipo). Mismo multipart que el registro, con la tarjeta opcional.
/// Corregir lo devuelve a revisión; editar solo vuelve a revisión si cambia la placa o la tarjeta, y mientras tanto
/// la placa aprobada sigue autorizada.
/// </summary>
public sealed record UpdateMyVehicleCommand(
    Guid VehicleId, VehicleType? Type, string? Plate, string? Brand, string? Color, bool OtherFormat,
    Stream? Card, string? CardExtension, string? CardFileName, string? CardContentType) : IRequest<Result<VehicleDto>>;

public sealed class UpdateMyVehicleValidator : AbstractValidator<UpdateMyVehicleCommand>
{
    public UpdateMyVehicleValidator()
    {
        RuleFor(x => x.Type).NotNull().WithMessage("Elige el tipo");
        RuleFor(x => Vehicle.CleanPlate(x.Plate)).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Escribe la placa")
            .MaximumLength(10).WithMessage("La placa puede tener hasta 10 caracteres")
            .Must((x, plate) => x.OtherFormat || x.Type is null || Vehicle.IsValidPlate(x.Type.Value, plate))
            .WithMessage(x => x.Type == VehicleType.Car
                ? "Escríbela como ABC123: tres letras y tres números"
                : "Escríbela como ABC12D: tres letras y dos números y una letra")
            .OverridePropertyName("plate");
        RuleFor(x => x.Brand).NotEmpty().WithMessage("Escribe la marca").MaximumLength(40);
        RuleFor(x => x.Color).NotEmpty().WithMessage("Escribe el color").MaximumLength(30);
    }
}

public static class VehicleRejection
{
    /// <summary>Motivos del prototipo que obligan a subir una foto nueva al corregir (`pidenFotoNueva`).</summary>
    public static readonly string[] NeedNewCard = ["La foto de la tarjeta de propiedad no se lee", "La tarjeta es de otro vehículo"];
}

public sealed class UpdateMyVehicleHandler(
    IResidentialRepository repo, IVehicleRepository vehicles, IStorageService storage, IRuleRepository rules, ICurrentUser user, TimeProvider clock, ILogger<UpdateMyVehicleHandler> log)
    : IRequestHandler<UpdateMyVehicleCommand, Result<VehicleDto>>
{
    public static readonly Error CannotEdit = new(ErrorKind.Conflict, "Un vehículo dado de baja ya no se edita.");
    public static readonly Error NewCardRequired = new(ErrorKind.Validation, "Sube una foto nueva. La anterior fue rechazada", null,
        new Dictionary<string, object?> { ["errors"] = new Dictionary<string, string[]> { ["card"] = ["Sube una foto nueva. La anterior fue rechazada"] } });

    public async Task<Result<VehicleDto>> Handle(UpdateMyVehicleCommand request, CancellationToken ct)
    {
        var (found, error) = await MyVehicle.LoadAsync(repo, vehicles, user, request.VehicleId, ct);
        if (error is not null) return Result.Failure<VehicleDto>(error);
        var v = found!;
        if (v.Status == VehicleStatus.Deactivated) return Result.Failure<VehicleDto>(CannotEdit);
        var rejected = v.Status == VehicleStatus.Rejected;
        if (rejected && request.Card is null && VehicleRejection.NeedNewCard.Contains(v.RejectionReason)) return Result.Failure<VehicleDto>(NewCardRequired);

        var plate = Vehicle.CleanPlate(request.Plate);
        var others = (await vehicles.GetActiveForComplexAsync(v.ComplexId, ct)).Where(x => x.Id != v.Id).ToList();
        if (others.Any(x => x.UnitId == v.UnitId && x.Plate == plate)) return Result.Failure<VehicleDto>(VehicleErrors.RepeatedPlate);

        var now = clock.GetUtcNow();
        var approved = v.Status == VehicleStatus.Approved;
        // El prototipo también deja editar uno por aprobar: sigue por aprobar con los datos nuevos.
        var toReview = !approved || plate != v.Plate || request.Card is not null;
        if (request.Card is not null)
        {
            var old = v.CardKey;
            v.CardKey = await storage.SaveAsync(request.Card, $"tarjetas/{v.ComplexId}", request.CardExtension!, ct);
            v.CardFileName = request.CardFileName;
            v.CardContentType = request.CardContentType;
            // Una sola tarjeta por vehículo: la reemplazada ya no se usa.
            if (old is not null) await storage.DeleteAsync(old, ct);
        }
        if (approved && toReview) v.AuthorizedPlate = v.Plate;
        if (rejected)
        {
            v.CorrectedAt = now;
            v.CorrectedReason = v.RejectionReason;
            v.RejectionReason = null;
        }
        v.Type = request.Type!.Value;
        v.Plate = plate;
        v.Brand = request.Brand!.Trim();
        v.Color = request.Color!.Trim();
        v.OtherFormat = request.OtherFormat;
        if (toReview)
        {
            v.Status = VehicleStatus.PendingApproval;
            v.ReviewedAt = null;
            var unit = await repo.GetUnitAsync(v.UnitId, ct);
            v.Alerts = VehicleAlerts.For(v, unit?.AssignedParking ?? 0, others, (await RuleSet.LoadAsync(rules, v.ComplexId, ct)).VehicleAlert);
        }
        v.UpdatedAt = now;
        v.UpdatedBy = user.UserId;
        await vehicles.SaveChangesAsync(ct);
        if (toReview) log.LogInformation("Vehículo {Vehicle} de nuevo por aprobar: aviso a la administradora pendiente", v.Id);
        return Result.Success(v.ToDto());
    }
}

/// <summary>CU-1.03.05: «Retirar» borra la solicitud por aprobar; «Dar de baja» deja el aprobado en el historial.</summary>
public sealed record WithdrawVehicleCommand(Guid VehicleId) : IRequest<Result<bool>>;

/// <remarks>Si es el cambio en revisión de un vehículo aprobado, vuelve a quedar aprobado con su placa anterior.</remarks>
public sealed class WithdrawVehicleHandler(IResidentialRepository repo, IVehicleRepository vehicles, IStorageService storage, ICurrentUser user)
    : IRequestHandler<WithdrawVehicleCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(WithdrawVehicleCommand request, CancellationToken ct)
    {
        var (vehicle, error) = await MyVehicle.LoadAsync(repo, vehicles, user, request.VehicleId, ct);
        if (error is not null) return Result.Failure<bool>(error);
        if (vehicle!.Status != VehicleStatus.PendingApproval) return Result.Failure<bool>(VehicleErrors.CannotWithdraw);
        if (vehicle.AuthorizedPlate is { } authorized)
        {
            // Retirar el cambio de un vehículo aprobado lo deja como estaba: aprobado con la placa autorizada (*Supuesto*).
            vehicle.Plate = authorized;
            vehicle.AuthorizedPlate = null;
            vehicle.Status = VehicleStatus.Approved;
            vehicle.Alerts = [];
            await vehicles.SaveChangesAsync(ct);
            return Result.Success(true);
        }
        vehicles.Remove(vehicle);
        await vehicles.SaveChangesAsync(ct);
        if (vehicle.CardKey is not null) await storage.DeleteAsync(vehicle.CardKey, ct);
        return Result.Success(true);
    }
}

public sealed record DeactivateMyVehicleCommand(Guid VehicleId) : IRequest<Result<VehicleDto>>;

public sealed class DeactivateMyVehicleHandler(IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user, TimeProvider clock)
    : IRequestHandler<DeactivateMyVehicleCommand, Result<VehicleDto>>
{
    public async Task<Result<VehicleDto>> Handle(DeactivateMyVehicleCommand request, CancellationToken ct)
    {
        var (vehicle, error) = await MyVehicle.LoadAsync(repo, vehicles, user, request.VehicleId, ct);
        if (error is not null) return Result.Failure<VehicleDto>(error);
        if (vehicle!.Status != VehicleStatus.Approved) return Result.Failure<VehicleDto>(VehicleErrors.CannotDeactivate);
        var now = clock.GetUtcNow();
        vehicle.Status = VehicleStatus.Deactivated;
        vehicle.DeactivatedAt = now;
        vehicle.DeactivatedBy = DeactivatedBy.Resident;
        vehicle.AuthorizedPlate = null;
        vehicle.UpdatedAt = now;
        vehicle.UpdatedBy = user.UserId;
        // La foto de la tarjeta se conserva: la política de retención está bloqueada (T-1.03.01).
        await vehicles.SaveChangesAsync(ct);
        return Result.Success(vehicle.ToDto());
    }
}

/// <summary>Un vehículo de la unidad del residente; de otra unidad responde 404.</summary>
internal static class MyVehicle
{
    public static async Task<(Vehicle?, Error?)> LoadAsync(
        IResidentialRepository repo, IVehicleRepository vehicles, ICurrentUser user, Guid vehicleId, CancellationToken ct)
    {
        var home = await VehicleResidency.LoadAsync(repo, user, ct);
        if (home is null) return (null, VehicleErrors.NoUnit);
        var vehicle = await vehicles.GetAsync(vehicleId, ct);
        return vehicle is null || vehicle.UnitId != home.UnitId ? (null, VehicleErrors.NotFound) : (vehicle, null);
    }
}
