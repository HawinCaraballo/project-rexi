using Rexi.Application.Common;
using Rexi.Domain.Vehicles;

namespace Rexi.Application.Vehicles;

/// <summary>Avisos de vehículos (E03): a la administración cuando hay uno por aprobar y al residente cuando se decide.</summary>
public interface IVehicleNotifier
{
    /// <summary>A la administración: registraron o corrigieron un vehículo.</summary>
    Task SubmittedAsync(Vehicle vehicle, CancellationToken ct);
    /// <summary>Al residente: aprobado, rechazado (con el motivo) o dado de baja por la administración, según su estado.</summary>
    Task ReviewedAsync(Vehicle vehicle, CancellationToken ct);
}

public interface IVehicleRepository
{
    /// <summary>Vehículos de una unidad, del más reciente al más antiguo (Mis vehículos).</summary>
    Task<IReadOnlyList<Vehicle>> GetForUnitAsync(Guid unitId, CancellationToken ct);
    /// <summary>Vehículos por aprobar o aprobados del conjunto (para calcular las alertas).</summary>
    Task<IReadOnlyList<Vehicle>> GetActiveForComplexAsync(Guid complexId, CancellationToken ct);
    Task<Vehicle?> GetAsync(Guid vehicleId, CancellationToken ct);
    /// <summary>Lista de la administradora, del registrado más antiguo al más reciente (CU-1.03.06).</summary>
    Task<PagedResult<AdminVehicleRow>> ListAsync(Guid complexId, VehicleView view, Guid? towerId, DateOnly? since, int page, int pageSize, CancellationToken ct);
    Task<int> CountPendingAsync(Guid complexId, CancellationToken ct);
    /// <summary>Unidad (torre y número) y nombre del residente de un vehículo.</summary>
    Task<AdminVehicleRow?> GetRowAsync(Guid vehicleId, CancellationToken ct);
    Task<IReadOnlyList<Vehicle>> GetManyAsync(Guid complexId, IEnumerable<Guid> ids, CancellationToken ct);
    void Add(Vehicle vehicle);
    void Remove(Vehicle vehicle);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Vistas de «Mostrar» en la lista de la administradora.</summary>
public enum VehicleView
{
    Pending,
    Alerts,
    Approved,
    Rejected,
    Deactivated,
}

/// <summary>Un vehículo con su unidad y su residente (lista y detalle de la administradora).</summary>
public sealed record AdminVehicleRow(Vehicle Vehicle, string TowerName, string Number, string? ResidentName);

/// <summary>Vehículo como lo ve el residente. <c>Alerts</c> no se muestran al residente; las usa la administradora.</summary>
public sealed record VehicleDto(
    Guid Id, VehicleType Type, string Plate, string Brand, string Color, VehicleStatus Status,
    string? RejectionReason, DateTimeOffset RegisteredAt, IReadOnlyList<VehicleAlert> Alerts);

/// <summary>Mis vehículos: la unidad del residente y sus vehículos, lo más reciente arriba.</summary>
public sealed record MyVehiclesDto(string TowerName, string Number, IReadOnlyList<VehicleDto> Vehicles);

public static class VehicleMapping
{
    public static VehicleDto ToDto(this Vehicle v) =>
        new(v.Id, v.Type, v.Plate, v.Brand, v.Color, v.Status, v.RejectionReason, v.CreatedAt, v.Alerts);
}

/// <summary>Alertas de un vehículo contra los activos del conjunto (CU-1.03.10). Informan y no bloquean.</summary>
public static class VehicleAlerts
{
    /// <summary>
    /// La alerta de más vehículos que parqueaderos depende de la regla «Avisar si una unidad tiene más vehículos que
    /// parqueaderos» (A8, E09). La de tarjeta a otro nombre es *Dato pendiente*.
    /// </summary>
    public static List<VehicleAlert> For(Vehicle vehicle, int assignedParking, IEnumerable<Vehicle> activeInComplex, bool parkingAlert = true)
    {
        var others = activeInComplex.Where(x => x.Id != vehicle.Id && x.IsActive).ToList();
        var inUnit = others.Count(x => x.UnitId == vehicle.UnitId) + 1;
        var alerts = new List<VehicleAlert>();
        if (others.Any(x => x.Plate == vehicle.Plate && x.UnitId != vehicle.UnitId)) alerts.Add(VehicleAlert.PlateInOtherUnit);
        if (parkingAlert && assignedParking > 0 && inUnit > assignedParking) alerts.Add(VehicleAlert.MoreVehiclesThanParking);
        if (assignedParking == 0) alerts.Add(VehicleAlert.NoParking);
        if (vehicle.OtherFormat || !Vehicle.IsValidPlate(vehicle.Type, vehicle.Plate)) alerts.Add(VehicleAlert.OtherFormat);
        return alerts;
    }
}
