using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Hangfire;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Rexi.Application.Notifications;
using Rexi.Domain.Notifications;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Notifications;

// Canales externos (openspec/changes/centro-notificaciones, 4.1). Cada uno se activa solo si está configurado; sin él, el envío queda en el log.

public static class ExternalChannels
{
    public static IServiceCollection AddExternalNotificationChannels(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IDeliveryTrigger, NoDeliveryTrigger>();
        if (!string.IsNullOrWhiteSpace(config["Email:ApiKey"]) && !string.IsNullOrWhiteSpace(config["Email:From"]))
        {
            services.AddHttpClient(SendGridEmailChannel.HttpClientName, c =>
            {
                c.BaseAddress = new Uri(config["Email:BaseUrl"] ?? "https://api.sendgrid.com");
                c.Timeout = TimeSpan.FromSeconds(20);
                c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", config["Email:ApiKey"]);
            });
            services.AddScoped<IExternalNotificationChannel, SendGridEmailChannel>();
        }
        if (!string.IsNullOrWhiteSpace(config["Push:ServiceAccount"]))
        {
            services.AddHttpClient(FirebasePushChannel.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(20));
            services.AddSingleton(sp => new FirebaseTokens(FirebaseAccount.Parse(config["Push:ServiceAccount"]!), sp.GetRequiredService<IHttpClientFactory>(), sp.GetRequiredService<TimeProvider>()));
            services.AddScoped<IExternalNotificationChannel, FirebasePushChannel>();
        }
        return services;
    }

    internal static string? Url(IConfiguration config, string? link) =>
        link is null ? null : $"{(config["App:FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/')}{link}";

    /// <summary>Un 4xx no se arregla reintentando, salvo tiempo agotado, demasiadas peticiones o una llave que aún se puede corregir.</summary>
    internal static Exception Error(string provider, HttpStatusCode status) =>
        (int)status is >= 400 and < 500 && status is not (HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            ? new ChannelRejectedException($"{provider} rechazó el envío ({(int)status})")
            : new HttpRequestException($"{provider} respondió {(int)status}", null, status);
}

/// <summary>Correo por la API REST de SendGrid (`agent.md`). Texto plano: el diseño del correo es *Dato pendiente*.</summary>
public sealed class SendGridEmailChannel(IHttpClientFactory http, RexiDbContext db, IConfiguration config) : IExternalNotificationChannel
{
    public const string HttpClientName = "sendgrid";

    public NotificationChannel Channel => NotificationChannel.Email;

    public async Task<ChannelResult> SendAsync(Guid userId, string title, string body, string? link, CancellationToken ct)
    {
        var to = await db.Users.AsNoTracking().Where(u => u.Id == userId && u.IsActive).Select(u => u.Email).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(to)) return ChannelResult.NoRecipient;
        var url = ExternalChannels.Url(config, link);
        var text = $"{body}\n\n{(url is null ? "" : $"Míralo en Rexi: {url}\n\n")}Puedes elegir qué te avisamos por correo en Notificaciones.";
        using var res = await http.CreateClient(HttpClientName).PostAsJsonAsync("/v3/mail/send", new
        {
            personalizations = new[] { new { to = new[] { new { email = to } } } },
            from = new { email = config["Email:From"], name = config["Email:FromName"] ?? "Rexi" },
            subject = title,
            content = new[] { new { type = "text/plain", value = text } },
            // Sin rastreo: los enlaces llegan tal cual y no se mide quién abre.
            tracking_settings = new { click_tracking = new { enable = false }, open_tracking = new { enable = false } },
        }, ct);
        return res.IsSuccessStatusCode ? ChannelResult.Sent : throw ExternalChannels.Error("SendGrid", res.StatusCode);
    }
}

/// <summary>Lo que se usa del JSON de la cuenta de servicio de Firebase.</summary>
public sealed record FirebaseAccount(string ProjectId, string ClientEmail, string PrivateKey)
{
    public static FirebaseAccount Parse(string json)
    {
        try
        {
            var root = JsonDocument.Parse(json).RootElement;
            return new FirebaseAccount(root.GetProperty("project_id").GetString()!, root.GetProperty("client_email").GetString()!, root.GetProperty("private_key").GetString()!);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Sin la causa: el mensaje original podría traer parte de la llave.
            throw new InvalidOperationException("Push:ServiceAccount no es el JSON de una cuenta de servicio de Firebase.");
        }
    }
}

/// <summary>Token de Google para FCM: se firma con la cuenta de servicio y se reutiliza hasta poco antes de vencer.</summary>
public sealed class FirebaseTokens(FirebaseAccount account, IHttpClientFactory http, TimeProvider clock)
{
    private const string TokenUrl = "https://oauth2.googleapis.com/token";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private (string Value, DateTimeOffset Until)? _token;

    public string ProjectId => account.ProjectId;

    public async Task<string> GetAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            if (_token is { } t && t.Until > now) return t.Value;
            using var rsa = RSA.Create();
            rsa.ImportFromPem(account.PrivateKey);
            var assertion = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = account.ClientEmail,
                Audience = TokenUrl,
                IssuedAt = now.UtcDateTime,
                NotBefore = now.UtcDateTime,
                Expires = now.AddHours(1).UtcDateTime,
                Claims = new Dictionary<string, object> { ["scope"] = "https://www.googleapis.com/auth/firebase.messaging" },
                SigningCredentials = new SigningCredentials(new RsaSecurityKey(rsa) { CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } }, SecurityAlgorithms.RsaSha256),
            });
            using var res = await http.CreateClient(FirebasePushChannel.HttpClientName).PostAsync(TokenUrl, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = assertion,
            }), ct);
            if (!res.IsSuccessStatusCode) throw new HttpRequestException($"Google no entregó el token de FCM ({(int)res.StatusCode})", null, res.StatusCode);
            var body = await res.Content.ReadFromJsonAsync<JsonElement>(ct);
            var value = body.GetProperty("access_token").GetString()!;
            _token = (value, now.AddSeconds(body.GetProperty("expires_in").GetInt32() - 120));
            return value;
        }
        finally
        {
            _gate.Release();
        }
    }
}

/// <summary>Push por Firebase Cloud Messaging, API HTTP v1 (`agent.md`), a los dispositivos que registró la persona.</summary>
public sealed class FirebasePushChannel(IHttpClientFactory http, FirebaseTokens tokens, RexiDbContext db, IConfiguration config, ILogger<FirebasePushChannel> logger) : IExternalNotificationChannel
{
    public const string HttpClientName = "fcm";

    public NotificationChannel Channel => NotificationChannel.Push;

    public async Task<ChannelResult> SendAsync(Guid userId, string title, string body, string? link, CancellationToken ct)
    {
        var devices = await (from d in db.PushDevices join u in db.Users on d.UserId equals u.Id where d.UserId == userId && u.IsActive select new { d.Id, d.Token }).ToListAsync(ct);
        if (devices.Count == 0) return ChannelResult.NoRecipient;
        var url = ExternalChannels.Url(config, link);
        var client = http.CreateClient(HttpClientName);
        var sent = 0;
        Exception? error = null;
        foreach (var device in devices)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{Uri.EscapeDataString(tokens.ProjectId)}/messages:send")
            {
                Content = JsonContent.Create(new
                {
                    message = new
                    {
                        token = device.Token,
                        notification = new { title, body },
                        data = new Dictionary<string, string> { ["link"] = link ?? "" },
                        // FCM solo acepta enlaces https.
                        webpush = url?.StartsWith("https://", StringComparison.Ordinal) == true ? new { fcm_options = new { link = url } } : null,
                    },
                }, options: new JsonSerializerOptions(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }),
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetAsync(ct));
            using var res = await client.SendAsync(req, ct);
            if (res.IsSuccessStatusCode) sent++;
            else if (res.StatusCode == HttpStatusCode.NotFound && (await res.Content.ReadAsStringAsync(ct)).Contains("UNREGISTERED", StringComparison.Ordinal))
            {
                // La app se desinstaló o el permiso se quitó: ese dispositivo ya no sirve. Otro 404 (proyecto mal configurado) no borra nada.
                logger.LogInformation("Push: el dispositivo {Device} ya no está registrado; se borra", device.Id);
                await db.PushDevices.Where(d => d.Id == device.Id).ExecuteDeleteAsync(ct);
            }
            else error = ExternalChannels.Error("FCM", res.StatusCode);
        }
        // Si llegó al menos a un dispositivo no se reintenta: repetiría el aviso en los que sí lo recibieron.
        if (sent > 0) return ChannelResult.Sent;
        return error is null ? ChannelResult.NoRecipient : throw error;
    }
}

/// <summary>Sin Hangfire (pruebas): lo pendiente espera a quien llame al comando.</summary>
public sealed class NoDeliveryTrigger : IDeliveryTrigger
{
    public void Deliver() { }
}

/// <summary>Pide el envío ya. Si falla, el trabajo de cada minuto lo recoge.</summary>
public sealed class HangfireDeliveryTrigger(IBackgroundJobClient jobs, ILogger<HangfireDeliveryTrigger> logger) : IDeliveryTrigger
{
    public void Deliver()
    {
        try
        {
            jobs.Enqueue<NotificationDeliveryJob>(j => j.RunAsync(CancellationToken.None));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo pedir el envío inmediato de notificaciones; sale en la siguiente pasada");
        }
    }
}

/// <summary>Los reintentos y sus esperas viven en la tabla de envíos, así que Hangfire no repite el trabajo por su cuenta.</summary>
[AutomaticRetry(Attempts = 0)]
public sealed class NotificationDeliveryJob(ISender sender)
{
    public const string Id = "entregar-notificaciones";

    public Task RunAsync(CancellationToken ct) => sender.Send(new DeliverPendingNotificationsCommand(), ct);
}
