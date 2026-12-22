using Rexi.Domain.Common;

namespace Rexi.Domain.Finance;

/// <summary>Estado de un pago en línea. Solo el aprobado deja un <see cref="Payment"/> aplicado.</summary>
public enum PaymentIntentStatus
{
    /// <summary>El residente fue a la página del proveedor y aún no hay respuesta definitiva.</summary>
    Pending,
    Approved,
    Failed,
}

/// <summary>
/// Intención de pago en línea: lo que el residente quiso pagar y lo que respondió el proveedor. El saldo no cambia mientras esté pendiente.
/// </summary>
public sealed class PaymentIntent : AuditableEntity
{
    /// <summary>Tiempo sin respuesta antes de preguntarle al proveedor (*Supuesto*: 30 minutos). También es la espera entre consultas.</summary>
    public static readonly TimeSpan CheckAfter = TimeSpan.FromMinutes(30);

    /// <summary>Para EF Core.</summary>
    private PaymentIntent() { }

    public PaymentIntent(Guid complexId, Guid unitId, Guid userId, string payerName, decimal amount, string provider, string reference, DateTimeOffset now)
    {
        ComplexId = complexId;
        UnitId = unitId;
        UserId = userId;
        PayerName = payerName;
        Amount = amount;
        Provider = provider;
        Reference = reference;
        CreatedAt = now;
        NextCheckAt = now + CheckAfter;
    }

    public Guid ComplexId { get; private set; }
    public Guid UnitId { get; private set; }
    public Guid UserId { get; private set; }
    public string PayerName { get; private set; } = string.Empty;
    /// <summary>Saldo de las cuotas enviadas al iniciar. El pago se aplica por lo que confirme el proveedor.</summary>
    public decimal Amount { get; private set; }
    public string Provider { get; private set; } = string.Empty;
    /// <summary>Referencia única que viaja al proveedor y vuelve en su notificación. No dice de quién es.</summary>
    public string Reference { get; private set; } = string.Empty;
    public string? CheckoutUrl { get; private set; }
    public PaymentIntentStatus Status { get; private set; } = PaymentIntentStatus.Pending;
    /// <summary>Identificador de la transacción en el proveedor.</summary>
    public string? TransactionId { get; private set; }
    public Guid? PaymentId { get; private set; }
    /// <summary>Cuándo preguntarle al proveedor si sigue sin responder. Null cuando ya hay resultado.</summary>
    public DateTimeOffset? NextCheckAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    public void SetCheckout(string url) => CheckoutUrl = url;

    /// <summary>La aparta antes de consultar al proveedor, para que otra instancia no la tome.</summary>
    public void ScheduleCheck(DateTimeOffset now) => NextCheckAt = now + CheckAfter;

    /// <summary>
    /// El proveedor aprobó. Vale aunque ya estuviera fallida: PSE puede confirmar tarde y el dinero ya entró.
    /// Devuelve false si ya estaba aprobada.
    /// </summary>
    public bool Approve(Guid paymentId, string? transactionId, DateTimeOffset now)
    {
        if (Status == PaymentIntentStatus.Approved) return false;
        Status = PaymentIntentStatus.Approved;
        PaymentId = paymentId;
        Resolve(transactionId, now);
        return true;
    }

    /// <summary>El proveedor rechazó o no conoce la transacción. Una aprobada no se devuelve: se anula aparte (CU-1.02.10).</summary>
    public bool Fail(string? transactionId, DateTimeOffset now)
    {
        if (Status != PaymentIntentStatus.Pending) return false;
        Status = PaymentIntentStatus.Failed;
        Resolve(transactionId, now);
        return true;
    }

    private void Resolve(string? transactionId, DateTimeOffset now)
    {
        TransactionId = transactionId ?? TransactionId;
        NextCheckAt = null;
        ResolvedAt = now;
    }
}
