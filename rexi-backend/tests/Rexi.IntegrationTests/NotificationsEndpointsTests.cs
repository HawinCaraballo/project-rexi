using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Notifications;
using Rexi.Domain.Notifications;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Centro de notificaciones (openspec/changes/centro-notificaciones): bandeja, lectura, preferencias y entrega sin duplicados.</summary>
[Collection(ApiCollection.Name)]
public class NotificationsEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<int> Unread(HttpClient c) => await c.GetFromJsonAsync<int>("/api/v1/me/notifications/unread-count");

    private static async Task<JsonElement[]> Inbox(HttpClient c) =>
        (await c.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications?pageSize=100")).GetProperty("items").EnumerateArray().ToArray();

    private async Task<Guid> UserId(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        return (await db.Residents.AsNoTracking().FirstAsync(r => r.Email == email)).UserId!.Value;
    }

    private static async Task<string> A103(HttpClient guard) =>
        (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/units")).EnumerateArray().First(u => u.GetProperty("label").GetString() == "A-103").GetProperty("id").GetString()!;

    private static async Task<string> RegisterParcel(HttpClient guard, string unitId)
    {
        var form = new MultipartFormDataContent { { new StringContent("package"), "kind" }, { new StringContent(unitId), "unitId" } };
        var res = await guard.PostAsync("/api/v1/gate/parcels", form);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task DeleteParcel(string id)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Database.ExecuteSqlInterpolatedAsync($"DELETE FROM parcels.parcels WHERE id = {Guid.Parse(id)}");
    }

    private static object Prefs(NotificationType type, bool inApp, bool email, bool push) => new { rows = new[] { new { type = type.ToString()[..1].ToLowerInvariant() + type.ToString()[1..], inApp, email, push } } };

    [Fact]
    public async Task Llega_una_encomienda_y_todos_en_la_unidad_tienen_su_aviso_leido_y_aislado()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var (ownerBefore, tenantBefore, guardBefore) = (await Unread(owner), await Unread(tenant), await Unread(guard));
        var parcel = await RegisterParcel(guard, await A103(guard));
        try
        {
            Assert.Equal(ownerBefore + 1, await Unread(owner));
            Assert.Equal(tenantBefore + 1, await Unread(tenant));
            // Aislamiento: quien no vive en la unidad no la recibe.
            Assert.Equal(guardBefore, await Unread(guard));

            var latest = (await Inbox(owner)).First(n => n.GetProperty("title").GetString() == "Llegó una encomienda");
            Assert.False(latest.GetProperty("read").GetBoolean());
            Assert.Equal("/residente/inicio", latest.GetProperty("link").GetString());
            var id = latest.GetProperty("id").GetString();

            // Una ajena responde 404, como si no existiera.
            Assert.Equal(HttpStatusCode.NotFound, (await guard.PostAsync($"/api/v1/me/notifications/{id}/read", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/v1/me/notifications/{id}/read", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/v1/me/notifications/{id}/read", null)).StatusCode);
            Assert.Equal(ownerBefore, await Unread(owner));
            Assert.Equal(tenantBefore + 1, await Unread(tenant));

            Assert.Equal(HttpStatusCode.NoContent, (await tenant.PostAsync("/api/v1/me/notifications/read-all", null)).StatusCode);
            Assert.Equal(0, await Unread(tenant));
            Assert.Equal((HttpStatusCode)422, (await owner.GetAsync("/api/v1/me/notifications?pageSize=0")).StatusCode);
        }
        finally { await DeleteParcel(parcel); }
    }

    [Fact]
    public async Task Un_comunicado_publicado_avisa_a_su_audiencia_con_el_titulo()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var unit = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("unitId").GetString()!;
        var before = await Unread(owner);
        var guardBefore = await Unread(guard);
        var form = new MultipartFormDataContent
        {
            { new StringContent("Corte de agua del sábado"), "title" }, { new StringContent("Habrá corte de 8 a 12"), "body" },
            { new StringContent("units"), "audience" }, { new StringContent("all"), "role" }, { new StringContent(unit), "unitIds" },
        };
        var res = await admin.PostAsync($"/api/v1/complexes/{DevSeeder.DemoComplexId}/announcements", form);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(before + 1, await Unread(owner));
        Assert.Equal(guardBefore, await Unread(guard));
        var n = (await Inbox(owner)).First(x => x.GetProperty("title").GetString() == "Nuevo comunicado");
        Assert.Equal("Corte de agua del sábado", n.GetProperty("body").GetString());
        Assert.Equal("/residente/comunicados", n.GetProperty("link").GetString());
    }

    [Fact]
    public async Task Apagar_la_app_para_un_tipo_deja_de_avisar_y_el_critico_no_se_apaga()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var unit = await A103(guard);
        var (ownerBefore, tenantBefore) = (await Unread(owner), await Unread(tenant));
        string? parcel = null;
        try
        {
            var saved = await owner.PutAsJsonAsync("/api/v1/me/notification-preferences", Prefs(NotificationType.ParcelArrived, inApp: false, email: false, push: false));
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            parcel = await RegisterParcel(guard, unit);
            Assert.Equal(ownerBefore, await Unread(owner));
            Assert.Equal(tenantBefore + 1, await Unread(tenant));

            // Todos los canales apagados en un aviso crítico: la app sigue encendida.
            var rows = await (await owner.PutAsJsonAsync("/api/v1/me/notification-preferences", Prefs(NotificationType.ArrearsBlock, false, false, false))).Content.ReadFromJsonAsync<JsonElement>();
            var critical = rows.EnumerateArray().Single(r => r.GetProperty("type").GetString() == "arrearsBlock");
            Assert.True(critical.GetProperty("critical").GetBoolean());
            Assert.True(critical.GetProperty("inApp").GetBoolean());
            Assert.False(critical.GetProperty("email").GetBoolean());
            var parcelRow = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/notification-preferences")).EnumerateArray().Single(r => r.GetProperty("type").GetString() == "parcelArrived");
            Assert.False(parcelRow.GetProperty("inApp").GetBoolean());
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync("/api/v1/me/notification-preferences", new { rows = new[] { new { type = "noExiste", inApp = true, email = true, push = true } } })).StatusCode);

            // El servicio entrega el crítico aunque todos los canales estén apagados.
            var key = $"test-critical:{Guid.NewGuid()}";
            using (var scope = factory.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<INotificationService>().PublishAsync(
                    new NotificationEvent(key, NotificationType.ArrearsBlock, DevSeeder.DemoComplexId, [await UserId("propietario@ejemplo.test")], "Tu unidad tiene un bloqueo", "Ponte al día para reservar.", "/residente/mi-cuenta"), CancellationToken.None);
            Assert.Contains(await Inbox(owner), n => n.GetProperty("title").GetString() == "Tu unidad tiene un bloqueo");
        }
        finally
        {
            await owner.PutAsJsonAsync("/api/v1/me/notification-preferences", new { rows = Enum.GetValues<NotificationType>().Select(t => new { type = t.ToString()[..1].ToLowerInvariant() + t.ToString()[1..], inApp = true, email = true, push = true }) });
            if (parcel is not null) await DeleteParcel(parcel);
        }
    }

    [Fact]
    public async Task Las_preferencias_ofrecen_solo_los_avisos_del_perfil()
    {
        async Task<string[]> Types(string email) => (await (await As(email)).GetFromJsonAsync<JsonElement>("/api/v1/me/notification-preferences"))
            .EnumerateArray().Select(r => r.GetProperty("type").GetString()!).ToArray();

        var admin = await Types("admin@ejemplo.test");
        Assert.Contains("pqrsReceived", admin);
        Assert.DoesNotContain("parcelDelivered", admin);
        var owner = await Types("propietario@ejemplo.test");
        Assert.Contains("parcelDelivered", owner);
        Assert.DoesNotContain("pqrsReceived", owner);
    }

    [Fact]
    public async Task El_mismo_evento_no_se_duplica_y_sin_destinatarios_no_crea_nada()
    {
        var owner = await As("propietario@ejemplo.test");
        var uid = await UserId("propietario@ejemplo.test");
        var before = await Unread(owner);
        var key = $"test-idem:{Guid.NewGuid()}";
        var e = new NotificationEvent(key, NotificationType.AnnouncementPublished, DevSeeder.DemoComplexId, [uid, uid], "Aviso repetido", "Una sola vez", null);
        using (var scope = factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<INotificationService>();
            await service.PublishAsync(e, CancellationToken.None);
            await service.PublishAsync(e, CancellationToken.None);
            await service.PublishAsync(e with { Key = $"test-empty:{Guid.NewGuid()}", UserIds = [] }, CancellationToken.None);
        }
        Assert.Equal(before + 1, await Unread(owner));
        Assert.Single((await Inbox(owner)).Where(n => n.GetProperty("title").GetString() == "Aviso repetido"));

        // Correo y push sin proveedor: la entrega queda registrada como omitida, y la app avisó una sola vez.
        using var check = factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<RexiDbContext>();
        var deliveries = await db.NotificationDeliveries.AsNoTracking().Where(d => d.EventKey == key).ToListAsync();
        Assert.Equal(3, deliveries.Count);
        Assert.Equal(DeliveryStatus.Sent, deliveries.Single(d => d.Channel == NotificationChannel.InApp).Status);
        Assert.All(deliveries.Where(d => d.Channel != NotificationChannel.InApp), d => Assert.Equal(DeliveryStatus.Skipped, d.Status));
    }

    [Fact]
    public async Task Sin_sesion_no_hay_bandeja()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/v1/me/notifications")).StatusCode);
    }
}
