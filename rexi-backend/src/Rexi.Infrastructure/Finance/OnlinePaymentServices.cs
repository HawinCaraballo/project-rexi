using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Finance;

namespace Rexi.Infrastructure.Finance;

/// <summary>
/// Pasarela de prueba para desarrollo: no mueve dinero. Su página (<c>FakeCheckoutController</c>) deja aprobar, rechazar o no responder, y avisa
/// por el mismo webhook firmado que usaría un proveedor real. Guarda las transacciones en memoria.
/// </summary>
public sealed class FakePaymentGateway(string secret, string apiUrl) : IPaymentGateway
{
    public const string Name = "fake";

    private sealed record Notice(string Reference, string Status, decimal Amount, string? TransactionId);

    private readonly ConcurrentDictionary<string, GatewayTransaction> _transactions = new();
    private readonly ConcurrentDictionary<string, GatewayCheckout> _checkouts = new();
    private readonly byte[] _key = Encoding.UTF8.GetBytes(secret);

    public string Provider => Name;

    public Task<string> CreateCheckoutAsync(GatewayCheckout checkout, CancellationToken ct)
    {
        _checkouts[checkout.Reference] = checkout;
        return Task.FromResult($"{apiUrl.TrimEnd('/')}/api/v1/payments/gateway/{Name}/checkout?reference={Uri.EscapeDataString(checkout.Reference)}");
    }

    public GatewayCheckout? FindCheckout(string reference) => _checkouts.GetValueOrDefault(reference);

    /// <summary>Lo que respondería el proveedor al consultarle. No avisa por el webhook.</summary>
    public void Resolve(GatewayTransaction transaction) => _transactions[transaction.Reference] = transaction;

    public Task<GatewayTransaction> GetStatusAsync(string reference, CancellationToken ct) =>
        Task.FromResult(_transactions.GetValueOrDefault(reference) ?? new GatewayTransaction(reference, GatewayStatus.Unknown, 0));

    /// <summary>Notificación firmada, como la enviaría el proveedor.</summary>
    public (string Body, string Signature) Notify(GatewayTransaction t)
    {
        var body = JsonSerializer.Serialize(new Notice(t.Reference, t.Status.ToString(), t.Amount, t.TransactionId), JsonSerializerOptions.Web);
        return (body, Convert.ToHexStringLower(Sign(body)));
    }

    public GatewayTransaction? ReadNotification(string body, string? signature)
    {
        if (string.IsNullOrEmpty(signature)) return null;
        var expected = Encoding.ASCII.GetBytes(Convert.ToHexStringLower(Sign(body)));
        // En tiempo constante: comparar letra por letra dejaría adivinar la firma.
        if (!CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(signature))) return null;
        try
        {
            var n = JsonSerializer.Deserialize<Notice>(body, JsonSerializerOptions.Web);
            return n?.Reference is { Length: > 0 } reference && Enum.TryParse<GatewayStatus>(n.Status, out var status) && Enum.IsDefined(status)
                ? new GatewayTransaction(reference, status, n.Amount, n.TransactionId)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private byte[] Sign(string body) => HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(body));
}

/// <summary>Concilia los pagos en línea que llevan 30 minutos sin respuesta del proveedor.</summary>
public sealed class OnlinePaymentReconciliationWorker(IServiceScopeFactory scopes, ILogger<OnlinePaymentReconciliationWorker> logger) : BackgroundService
{
    private const int MaxPerRun = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                for (var i = 0; i < MaxPerRun; i++)
                {
                    using var scope = scopes.CreateScope();
                    if (!await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReconcileOnlinePaymentCommand(), stoppingToken)) break;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la conciliación de pagos en línea");
            }
        }
    }
}

public static class OnlinePaymentServices
{
    /// <summary>
    /// <c>Payments:Provider</c>: vacío (por defecto) deja el pago en línea apagado; «fake» es la pasarela de prueba, solo en desarrollo.
    /// Cualquier otro valor detiene el arranque: es mejor que aceptar pagos con una pasarela que no existe.
    /// </summary>
    public static IServiceCollection AddOnlinePayments(this IServiceCollection services, IConfiguration config, IHostEnvironment environment)
    {
        services.AddScoped<IPaymentIntentRepository, PaymentIntentRepository>();
        switch (config["Payments:Provider"]?.Trim().ToLowerInvariant())
        {
            case null or "":
                return services;
            case FakePaymentGateway.Name when environment.IsDevelopment():
                // Sin secreto propio, uno al azar por arranque: basta para que la página de prueba firme sus avisos.
                var secret = config["Payments:WebhookSecret"] is { Length: > 0 } s ? s : Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                services.AddSingleton(new FakePaymentGateway(secret, config["Payments:FakeApiUrl"] is { Length: > 0 } url ? url : "http://localhost:5080"));
                services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<FakePaymentGateway>());
                break;
            case FakePaymentGateway.Name:
                throw new InvalidOperationException("La pasarela de prueba (Payments:Provider=fake) solo funciona en desarrollo.");
            case var other:
                throw new InvalidOperationException($"Payments:Provider no reconoce «{other}».");
        }
        services.AddHostedService<OnlinePaymentReconciliationWorker>();
        return services;
    }
}
