using Rexi.Domain.Common;

namespace Rexi.Domain.Vehicles;

public enum VehicleType
{
    Car,
    Motorcycle,
}

/// <summary>Estado del vehículo (E03). Por aprobar y aprobado ocupan la placa y el parqueadero; rechazado y dado de baja no.</summary>
public enum VehicleStatus
{
    PendingApproval,
    Approved,
    Rejected,
    Deactivated,
}

/// <summary>Quién lo registró: el residente desde la app o la importación inicial (E01, *Supuesto*).</summary>
public enum VehicleOrigin
{
    Resident,
    Import,
}

/// <summary>Alertas que informan a la administradora y no bloquean (CU-1.03.10).</summary>
public enum VehicleAlert
{
    PlateInOtherUnit,
    MoreVehiclesThanParking,
    NoParking,
    OtherFormat,
}

/// <summary>Quién dio de baja el vehículo (CU-1.03.05, .09 y .11).</summary>
public enum DeactivatedBy
{
    Resident,
    Admin,
    ContractEnd,
}

/// <summary>Vehículo de una unidad, registrado por un residente que vive en ella (E03 › CU-1.03.01).</summary>
public sealed class Vehicle : AuditableEntity
{
    public Guid ComplexId { get; init; }
    public Guid UnitId { get; init; }
    /// <summary>Residente que lo registró.</summary>
    public Guid ResidentUserId { get; init; }
    public VehicleType Type { get; set; }
    /// <summary>En mayúsculas, sin espacios ni guiones.</summary>
    public required string Plate { get; set; }
    public required string Brand { get; set; }
    public required string Color { get; set; }
    /// <summary>«Mi placa tiene otro formato»: diplomática, antigua o extranjera (M17).</summary>
    public bool OtherFormat { get; set; }
    public VehicleStatus Status { get; set; } = VehicleStatus.PendingApproval;
    public VehicleOrigin Origin { get; init; } = VehicleOrigin.Resident;
    public List<VehicleAlert> Alerts { get; set; } = [];
    public string? RejectionReason { get; set; }
    /// <summary>Foto o PDF de la tarjeta de propiedad. Solo la lee la administradora (T-1.03.01).</summary>
    public string? CardKey { get; set; }
    public string? CardFileName { get; set; }
    public string? CardContentType { get; set; }
    /// <summary>Cuándo la administradora lo aprobó o rechazó; con esto se ofrece «Deshacer» (CU-1.03.07).</summary>
    public DateTimeOffset? ReviewedAt { get; set; }

    /// <summary>
    /// Placa que portería sigue viendo como autorizada mientras un cambio de un vehículo aprobado está en revisión
    /// (CU-1.03.04). Solo cuenta si el vehículo no está aprobado; se borra al volver a editarlo o al darlo de baja.
    /// </summary>
    public string? AuthorizedPlate { get; set; }

    /// <summary>Reenviado por el residente tras corregir un rechazo (CU-1.03.03): cuándo y el motivo del rechazo.</summary>
    public DateTimeOffset? CorrectedAt { get; set; }
    public string? CorrectedReason { get; set; }
    public DateTimeOffset? DeactivatedAt { get; set; }
    public DeactivatedBy? DeactivatedBy { get; set; }

    public bool IsActive => Status is VehicleStatus.PendingApproval or VehicleStatus.Approved;

    /// <summary>Carro ABC123 o moto ABC12D.</summary>
    public static bool IsValidPlate(VehicleType type, string plate) =>
        System.Text.RegularExpressions.Regex.IsMatch(plate, type == VehicleType.Car ? "^[A-Z]{3}[0-9]{3}$" : "^[A-Z]{3}[0-9]{2}[A-Z]$");

    /// <summary>Mayúsculas, sin espacios ni guiones.</summary>
    public static string CleanPlate(string? plate) =>
        new string((plate ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();
}
