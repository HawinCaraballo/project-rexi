using Rexi.Application.Vehicles;
using Rexi.Domain.Vehicles;

namespace Rexi.UnitTests.Vehicles;

public class VehicleAlertsTests
{
    private static readonly Guid Complex = Guid.NewGuid();

    private static Vehicle Car(Guid unit, string plate, VehicleStatus status = VehicleStatus.Approved, bool otherFormat = false) => new()
    {
        ComplexId = Complex, UnitId = unit, Type = VehicleType.Car, Plate = plate, Brand = "Mazda", Color = "Rojo",
        Status = status, OtherFormat = otherFormat,
    };

    [Theory]
    [InlineData(VehicleType.Car, "MNP382", true)]
    [InlineData(VehicleType.Car, "MNP38", false)]
    [InlineData(VehicleType.Motorcycle, "TUV28G", true)]
    [InlineData(VehicleType.Motorcycle, "MNP382", false)]
    public void La_placa_cumple_el_formato_de_su_tipo(VehicleType type, string plate, bool valid) =>
        Assert.Equal(valid, Vehicle.IsValidPlate(type, plate));

    [Fact]
    public void La_placa_se_guarda_en_mayusculas_sin_espacios_ni_guiones() =>
        Assert.Equal("MNP382", Vehicle.CleanPlate(" mnp-38 2 "));

    [Fact]
    public void Placa_en_otra_unidad_y_mas_vehiculos_que_parqueaderos()
    {
        var mine = Guid.NewGuid();
        var other = Guid.NewGuid();
        var active = new[] { Car(other, "JHK123"), Car(mine, "BKP100") };
        var alerts = VehicleAlerts.For(Car(mine, "JHK123", VehicleStatus.PendingApproval), assignedParking: 1, active);
        Assert.Equal([VehicleAlert.PlateInOtherUnit, VehicleAlert.MoreVehiclesThanParking], alerts);
    }

    [Fact]
    public void Lo_rechazado_o_dado_de_baja_no_cuenta()
    {
        var mine = Guid.NewGuid();
        var active = new[] { Car(Guid.NewGuid(), "JHK123", VehicleStatus.Deactivated), Car(mine, "BKP100", VehicleStatus.Rejected) };
        Assert.Empty(VehicleAlerts.For(Car(mine, "JHK123", VehicleStatus.PendingApproval), assignedParking: 1, active));
    }

    [Fact]
    public void Sin_parqueadero_y_otro_formato()
    {
        var alerts = VehicleAlerts.For(Car(Guid.NewGuid(), "CD0412", VehicleStatus.PendingApproval, otherFormat: true), assignedParking: 0, []);
        Assert.Equal([VehicleAlert.NoParking, VehicleAlert.OtherFormat], alerts);
    }
}
