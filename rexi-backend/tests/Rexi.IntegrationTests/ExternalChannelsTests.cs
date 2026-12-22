using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Rexi.Application.Notifications;
using Rexi.Domain.Notifications;
using Rexi.Infrastructure.Notifications;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Correo y push (openspec/changes/centro-notificaciones, 4.1) contra un proveedor de mentira: nunca sale a internet.</summary>
[Collection(ApiCollection.Name)]
public class ExternalChannelsTests(RexiApiFactory factory)
{
    private sealed class Clock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Provider : HttpMessageHandler, IHttpClientFactory
    {
        public Func<HttpRequestMessage, HttpResponseMessage> Reply { get; set; } = _ => new(HttpStatusCode.Accepted);
        public List<(string Url, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls.Add((request.RequestUri!.ToString(), request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
            return Reply(request);
        }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false) { BaseAddress = new Uri("https://proveedor.test") };
    }

    private static readonly IConfiguration Config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Email:From"] = "avisos@ejemplo.test", ["App:FrontendUrl"] = "https://rexi.test",
    }).Build();

    private sealed class Trigger : IDeliveryTrigger
    {
        public int Times { get; private set; }
        public void Deliver() => Times++;
    }

    private async Task<Guid> Owner(RexiDbContext db) => (await db.Users.AsNoTracking().SingleAsync(u => u.Email == "propietario@ejemplo.test")).Id;

    private static NotificationEvent Event(string key, Guid user, string? link = "/residente/comunicados") =>
        new(key, NotificationType.AnnouncementPublished, DevSeeder.DemoComplexId, [user], "Nuevo comunicado", "Corte de agua del sábado", link);

    private static DeliverPendingNotificationsHandler Worker(RexiDbContext db, IExternalNotificationChannel[] channels, TimeProvider clock) =>
        new(new NotificationRepository(db), channels, NullLogger<DeliverPendingNotificationsHandler>.Instance, clock);

    [Fact]
    public async Task Si_falla_el_correo_se_reintenta_despues_y_la_app_avisa_una_sola_vez()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var (user, key) = (await Owner(db), $"test-mail:{Guid.NewGuid()}");
        var clock = new Clock(DateTimeOffset.UtcNow);
        var provider = new Provider { Reply = _ => new(HttpStatusCode.ServiceUnavailable) };
        IExternalNotificationChannel[] channels = [new SendGridEmailChannel(provider, db, Config)];
        var trigger = new Trigger();
        await new NotificationService(new NotificationRepository(db), channels, trigger, NullLogger<NotificationService>.Instance, clock).PublishAsync(Event(key, user), default);

        // Publicar no espera al proveedor: el correo queda pendiente y se pide su envío.
        Assert.Empty(provider.Calls);
        Assert.Equal(1, trigger.Times);
        Task<NotificationDelivery> Mail() => db.NotificationDeliveries.AsNoTracking().SingleAsync(d => d.EventKey == key && d.Channel == NotificationChannel.Email);
        Assert.Equal(DeliveryStatus.Pending, (await Mail()).Status);
        Assert.Equal(DeliveryStatus.Skipped, (await db.NotificationDeliveries.AsNoTracking().SingleAsync(d => d.EventKey == key && d.Channel == NotificationChannel.Push)).Status);

        Assert.Equal(0, await Worker(db, channels, clock).Handle(new(), default));
        var failed = await Mail();
        Assert.Equal((DeliveryStatus.Pending, 1), (failed.Status, failed.Attempts));
        Assert.Contains("503", failed.Error);

        // Antes de tiempo no insiste; al cumplirse la espera, sí, y llega.
        provider.Reply = _ => new(HttpStatusCode.Accepted);
        Assert.Equal(0, await Worker(db, channels, clock).Handle(new(), default));
        Assert.Single(provider.Calls);
        clock.Now += TimeSpan.FromMinutes(2);
        Assert.Equal(1, await Worker(db, channels, clock).Handle(new(), default));
        var sent = await Mail();
        Assert.Equal((DeliveryStatus.Sent, 2), (sent.Status, sent.Attempts));
        Assert.Null(sent.Body);
        Assert.Equal(0, await Worker(db, channels, clock).Handle(new(), default));
        Assert.Equal(2, provider.Calls.Count);
        Assert.Equal(1, await db.Notifications.CountAsync(n => n.EventKey == key));

        var body = JsonDocument.Parse(provider.Calls[1].Body).RootElement;
        Assert.Equal("propietario@ejemplo.test", body.GetProperty("personalizations")[0].GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Contains("https://rexi.test/residente/comunicados", body.GetProperty("content")[0].GetProperty("value").GetString());
    }

    [Fact]
    public async Task Un_rechazo_no_se_reintenta_y_dos_procesos_no_toman_el_mismo_envio()
    {
        using var scope = factory.Services.CreateScope();
        using var other = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var db2 = other.ServiceProvider.GetRequiredService<RexiDbContext>();
        var (user, key) = (await Owner(db), $"test-reject:{Guid.NewGuid()}");
        var clock = new Clock(DateTimeOffset.UtcNow);
        var provider = new Provider { Reply = _ => new(HttpStatusCode.BadRequest) };
        IExternalNotificationChannel[] channels = [new SendGridEmailChannel(provider, db, Config)];
        await new NotificationService(new NotificationRepository(db), channels, new Trigger(), NullLogger<NotificationService>.Instance, clock).PublishAsync(Event(key, user), default);

        Assert.Single(await new NotificationRepository(db2).ClaimPendingAsync(50, clock.Now, TimeSpan.FromMinutes(10), default), d => d.EventKey == key);
        await Worker(db, channels, clock).Handle(new(), default);
        Assert.Empty(provider.Calls);

        // Si quien lo tomó muere, se retoma al vencer el plazo.
        clock.Now += TimeSpan.FromMinutes(11);
        db.ChangeTracker.Clear();
        await Worker(db, channels, clock).Handle(new(), default);
        var d = await db.NotificationDeliveries.AsNoTracking().SingleAsync(x => x.EventKey == key && x.Channel == NotificationChannel.Email);
        Assert.Equal((DeliveryStatus.Failed, 1), (d.Status, d.Attempts));
    }

    [Fact]
    public async Task Push_llega_a_los_dispositivos_registrados_y_borra_el_que_ya_no_existe()
    {
        var c = factory.CreateClient();
        var login = await (await c.PostAsJsonAsync("/api/v1/auth/login", new { email = "propietario@ejemplo.test", password = RexiApiFactory.Password })).Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());
        var (good, gone) = ($"bueno-{Guid.NewGuid()}", $"viejo-{Guid.NewGuid()}");
        foreach (var token in new[] { good, gone, good })
            Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync("/api/v1/me/push-devices", new { token })).StatusCode);
        Assert.Equal((HttpStatusCode)422, (await c.PostAsJsonAsync("/api/v1/me/push-devices", new { token = "" })).StatusCode);
        var active = await c.GetFromJsonAsync<JsonElement>("/api/v1/me/notification-channels");
        Assert.False(active.GetProperty("email").GetBoolean());
        Assert.False(active.GetProperty("push").GetBoolean());
        Assert.Equal(2, active.GetProperty("devices").GetInt32());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        using var rsa = RSA.Create(2048);
        var account = FirebaseAccount.Parse(JsonSerializer.Serialize(new { project_id = "rexi-prueba", client_email = "robot@rexi-prueba.test", private_key = rsa.ExportPkcs8PrivateKeyPem() }));
        var provider = new Provider();
        var detail = """{"error":{"status":"NOT_FOUND"}}""";
        provider.Reply = req => req.RequestUri!.Host == "oauth2.googleapis.com"
            ? new(HttpStatusCode.OK) { Content = JsonContent.Create(new { access_token = "de-prueba", expires_in = 3600 }) }
            : provider.Calls[^1].Body.Contains(gone)
                ? new(HttpStatusCode.NotFound) { Content = new StringContent(detail) }
                : new(HttpStatusCode.OK);
        var clock = new Clock(DateTimeOffset.UtcNow);
        var channel = new FirebasePushChannel(provider, new FirebaseTokens(account, provider, clock), db, Config, NullLogger<FirebasePushChannel>.Instance);

        // Un 404 que no dice «UNREGISTERED» no borra el dispositivo.
        Assert.Equal(ChannelResult.Sent, await channel.SendAsync(await Owner(db), "t", "b", null, default));
        Assert.True(await db.PushDevices.AnyAsync(d => d.Token == gone));
        detail = """{"error":{"status":"NOT_FOUND","details":[{"errorCode":"UNREGISTERED"}]}}""";
        provider.Calls.RemoveAll(c => c.Url.StartsWith("https://fcm"));

        Assert.Equal(ChannelResult.Sent, await channel.SendAsync(await Owner(db), "Llegó una encomienda", "Está en portería.", "/residente/inicio", default));
        // Un solo token de Google para todos los envíos.
        Assert.Single(provider.Calls, x => x.Url.StartsWith("https://oauth2.googleapis.com"));
        Assert.Equal(2, provider.Calls.Count(x => x.Url == "https://fcm.googleapis.com/v1/projects/rexi-prueba/messages:send"));
        Assert.Equal([good], await db.PushDevices.AsNoTracking().Where(d => d.Token == good || d.Token == gone).Select(d => d.Token).ToListAsync());

        var remove = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me/push-devices") { Content = JsonContent.Create(new { token = good }) };
        Assert.Equal(HttpStatusCode.NoContent, (await c.SendAsync(remove)).StatusCode);
        Assert.Equal(ChannelResult.NoRecipient, await channel.SendAsync(await Owner(db), "t", "b", null, default));
    }
}
