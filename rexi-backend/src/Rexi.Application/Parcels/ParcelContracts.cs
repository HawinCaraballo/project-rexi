using Rexi.Application.Common;
using Rexi.Domain.Parcels;

namespace Rexi.Application.Parcels;

public interface IParcelRepository
{
    /// <summary>Encomiendas por entregar del conjunto (con y sin unidad).</summary>
    Task<IReadOnlyList<Parcel>> PendingAsync(Guid complexId, CancellationToken ct);
    Task<IReadOnlyList<Parcel>> PendingOfUnitAsync(Guid unitId, CancellationToken ct);
    /// <summary>Entregadas (entrega vigente) entre dos momentos, con su entrega.</summary>
    Task<IReadOnlyList<Parcel>> DeliveredAsync(Guid complexId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
    Task<Parcel?> GetAsync(Guid id, CancellationToken ct);
    Task<ParcelDelivery?> GetDeliveryAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Parcel>> OfDeliveryAsync(Guid deliveryId, CancellationToken ct);
    Task<ParcelPickupCode?> GetCodeAsync(Guid unitId, CancellationToken ct);
    /// <summary>Por entregar, con unidad, sin recordatorio y que llegaron antes de <paramref name="arrivedBefore"/> (todos los conjuntos).</summary>
    Task<IReadOnlyList<Parcel>> DueForReminderAsync(DateTimeOffset arrivedBefore, CancellationToken ct);
    Task<int> CountPendingAsync(Guid complexId, CancellationToken ct);
    void Add(Parcel parcel);
    void Add(ParcelDelivery delivery);
    void Add(ParcelPickupCode code);
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Avisos al residente. *Dato pendiente:* app y correo; hoy quedan en el log.</summary>
public interface IParcelNotifier
{
    Task ArrivedAsync(Parcel parcel, string unit, CancellationToken ct);
    Task DeliveredAsync(ParcelDelivery delivery, string unit, int count, CancellationToken ct);
    Task ReminderAsync(Parcel parcel, CancellationToken ct);
}

public enum ParcelView
{
    /// <summary>Por entregar, con unidad.</summary>
    Pending,
    Unassigned,
    DeliveredToday,
}

public sealed record ParcelDeliveredDto(Guid DeliveryId, string To, DateTimeOffset At, ParcelDeliveryMethod Method);

/// <summary>Una encomienda. Nunca trae el código de retiro (CU-1.07.04-05).</summary>
public sealed record ParcelDto(
    Guid Id, Guid? UnitId, string? Unit, ParcelKind Kind, string? Sender, string? Recipient,
    DateTimeOffset ArrivedAt, bool Reminded, bool HasPhoto, ParcelDeliveredDto? Delivered);

public sealed record ParcelPersonDto(Guid Id, string Name);

/// <summary>Lo que necesita el diálogo «Entregar a {unidad}»: cuántas, si el código quedó bloqueado y quién puede recibir con documento.</summary>
public sealed record ParcelUnitDto(Guid UnitId, string Unit, int Pending, bool CodeLocked, int AttemptsLeft, IReadOnlyList<ParcelPersonDto> People);

public sealed record ParcelDeliveryDto(Guid Id, string Unit, string ReceivedBy, int Count, ParcelDeliveryMethod Method);

public sealed record MyParcelDto(ParcelKind Kind, string? Sender, DateTimeOffset ArrivedAt);

/// <summary>Tarjeta de C1 Inicio (CU-1.07.03): las pendientes de la unidad y su código de retiro.</summary>
public sealed record MyParcelsDto(Guid UnitId, IReadOnlyList<MyParcelDto> Pending, string? PickupCode);

public static class ParcelErrors
{
    public const int MaxAttempts = 3;
    public const string LockedCode = "codigo-bloqueado";

    public static readonly Error NotFound = new(ErrorKind.NotFound, "Esta encomienda ya no existe. Actualiza la lista.");
    public static readonly Error NothingToDeliver = new(ErrorKind.Conflict, "Esta unidad ya no tiene encomiendas por entregar. Actualiza la lista.");
    public static readonly Error AlreadyAssigned = new(ErrorKind.Conflict, "Esta encomienda ya tiene unidad. Actualiza la lista.");
    public static readonly Error CannotUndo = new(ErrorKind.Conflict, "Ya pasó el tiempo para deshacer la entrega.");
    public static readonly Error NoHome = new(ErrorKind.Forbidden, "Tu cuenta no tiene una unidad asignada");

    public static Error Locked(string unit) => new(
        ErrorKind.Conflict, $"El código de {unit} quedó bloqueado tras {MaxAttempts} intentos. Entrega solo con documento.",
        Extensions: new Dictionary<string, object?> { ["code"] = LockedCode });
}
