using Rexi.Application.Common;
using Rexi.Domain.Finance;

namespace Rexi.Application.Finance;

/// <summary>Lo que el proveedor dice de una transacción. <c>Unknown</c>: no conoce esa referencia.</summary>
public enum GatewayStatus
{
    Pending,
    Approved,
    Rejected,
    Unknown,
}

/// <summary><paramref name="Amount"/> en pesos. <paramref name="PaidAt"/>: cuándo pagó el residente, si el proveedor lo dice.</summary>
public sealed record GatewayTransaction(string Reference, GatewayStatus Status, decimal Amount, string? TransactionId = null, DateTimeOffset? PaidAt = null);

/// <param name="ReturnUrl">Página de Rexi a la que vuelve el residente al terminar.</param>
public sealed record GatewayCheckout(string Reference, decimal Amount, string ReturnUrl);

/// <summary>
/// Pasarela de pago. Una implementación por proveedor, elegida por configuración; sin ninguna registrada, el pago en línea está apagado.
/// Al proveedor solo van la referencia y el valor, nunca datos del residente.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>Nombre en minúscula; es el de la dirección de su webhook.</summary>
    string Provider { get; }

    /// <summary>Página del proveedor donde el residente paga.</summary>
    Task<string> CreateCheckoutAsync(GatewayCheckout checkout, CancellationToken ct);

    /// <summary>Verifica la firma y lee la notificación. Null si la firma no coincide o el contenido no se entiende.</summary>
    GatewayTransaction? ReadNotification(string body, string? signature);

    /// <summary>Pregunta por una transacción que no ha confirmado.</summary>
    Task<GatewayTransaction> GetStatusAsync(string reference, CancellationToken ct);
}

public interface IPaymentIntentRepository
{
    void Add(PaymentIntent intent);
    Task<PaymentIntent?> FindAsync(string reference, CancellationToken ct);
    /// <summary>La última intención sin respuesta de esa persona en esa unidad.</summary>
    Task<PaymentIntent?> FindPendingAsync(Guid unitId, Guid userId, CancellationToken ct);
    /// <summary>La que más lleva esperando que se le pregunte al proveedor.</summary>
    Task<PaymentIntent?> NextToCheckAsync(DateTimeOffset now, CancellationToken ct);
    /// <summary>Guarda. False si alguien se adelantó: suelta lo cargado para volver a leer.</summary>
    Task<bool> TrySaveAsync(CancellationToken ct);
}

/// <summary>Resultado del pago en línea para la pantalla de retorno. <c>ReceiptCode</c> solo si quedó aprobado.</summary>
public sealed record OnlinePaymentDto(string Reference, decimal Amount, PaymentIntentStatus Status, string? CheckoutUrl, string? ReceiptCode);

/// <summary>*Supuesto*: textos nuevos, sin fuente en el prototipo (salvo «Estás al día»).</summary>
public static class OnlinePaymentErrors
{
    public static readonly Error Off = new(ErrorKind.Unavailable, "El pago en línea no está disponible por ahora.");
    public static readonly Error NoBalance = new(ErrorKind.Conflict, "Estás al día");
    public static readonly Error ProviderDown = new(ErrorKind.Unavailable, "No pudimos abrir la página de pago. Intenta de nuevo.");
    public static readonly Error NotFound = new(ErrorKind.NotFound, "No encontramos ese pago.");
    public static readonly Error UnknownProvider = new(ErrorKind.NotFound, "Esa pasarela no está activa.");
    public static readonly Error BadSignature = new(ErrorKind.Unauthorized, "La firma no coincide.");
}
