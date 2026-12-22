using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Gate;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Avisos de portería en tiempo real y su respaldo por consulta (openspec/changes/centro-notificaciones, 5.1).</summary>
[Collection(ApiCollection.Name)]
public class GateAlertsTests(RexiApiFactory factory)
{
    private async Task<(HttpClient Client, string Token)> As(string email)
    {
        var c = factory.CreateClient();
        var body = await (await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password })).Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (c, token);
    }

    private HubConnection Hub(string? token) => new HubConnectionBuilder()
        .WithUrl(new Uri(factory.Server.BaseAddress, "/api/v1/hubs/gate"), o =>
        {
            o.Transports = HttpTransportType.LongPolling;
            o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            o.AccessTokenProvider = () => Task.FromResult(token);
        }).Build();

    private static async Task<JsonElement[]> Alerts(HttpClient c) => (await c.GetFromJsonAsync<JsonElement>("/api/v1/gate/alerts")).EnumerateArray().ToArray();

    private static bool Has(JsonElement[] rows, string text) => rows.Any(a => a.GetProperty("text").GetString()!.Contains(text));

    [Fact]
    public async Task Una_urgencia_llega_sin_recargar_y_sale_de_la_lista_al_atenderla()
    {
        var (guard, token) = await As("porteria@ejemplo.test");
        var (owner, _) = await As("propietario@ejemplo.test");
        var (admin, _) = await As("admin@ejemplo.test");
        await using var hub = Hub(token);
        var signals = new SemaphoreSlim(0);
        hub.On("alertsChanged", () => signals.Release());
        await hub.StartAsync();

        var place = $"Sótano {Guid.NewGuid():N}"[..20];
        var form = new MultipartFormDataContent { { new StringContent(place), "location" }, { new StringContent("Hay una fuga de gas muy fuerte"), "description" } };
        var res = await owner.PostAsync("/api/v1/me/incidents", form);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        try
        {
            Assert.True(await signals.WaitAsync(TimeSpan.FromSeconds(10)), "Portería no recibió la señal");
            var alert = (await Alerts(guard)).First(a => a.GetProperty("id").GetString() == id);
            Assert.Equal("incident", alert.GetProperty("kind").GetString());
            Assert.Contains(place, alert.GetProperty("text").GetString());

            // Una señal de otro conjunto no llega aquí.
            await factory.Services.GetRequiredService<IGateAlertSignal>().ChangedAsync(Guid.NewGuid(), default);
            Assert.False(await signals.WaitAsync(TimeSpan.FromMilliseconds(500)));

            // Sin conexión en tiempo real, la consulta sigue respondiendo.
            await hub.StopAsync();
            Assert.True(Has(await Alerts(guard), place));
            Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/v1/complexes/{DevSeeder.DemoComplexId}/incidents/{id}/status", new { status = "discarded", note = "Prueba" })).StatusCode);
            Assert.False(Has(await Alerts(guard), place));
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Incidents.Where(i => i.Id == Guid.Parse(id)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Una_visita_por_llegar_avisa_y_sale_al_cancelarla()
    {
        var (guard, token) = await As("porteria@ejemplo.test");
        var (owner, _) = await As("propietario@ejemplo.test");
        await using var hub = Hub(token);
        var signals = new SemaphoreSlim(0);
        hub.On("alertsChanged", () => signals.Release());
        await hub.StartAsync();

        var name = $"Visita {Guid.NewGuid():N}"[..16];
        var local = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).AddMinutes(30);
        async Task<string> Create(DateTimeOffset at, string who)
        {
            var res = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "oneTime", visitorName = who, date = at.ToString("yyyy-MM-dd"), time = at.ToString("HH:mm"), durationHours = 2 });
            Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
            return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        }
        var id = await Create(local, name);
        var later = await Create(local.AddDays(1), $"{name} mañana");
        try
        {
            Assert.True(await signals.WaitAsync(TimeSpan.FromSeconds(10)), "Portería no recibió la señal");
            var rows = await Alerts(guard);
            var alert = rows.First(a => a.GetProperty("id").GetString() == id);
            Assert.Equal("visit", alert.GetProperty("kind").GetString());
            Assert.Equal("A-103", alert.GetProperty("unit").GetString());
            Assert.DoesNotContain(rows, a => a.GetProperty("id").GetString() == later);
            Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/v1/me/visits/{id}/cancel", null)).StatusCode);
            Assert.False(Has(await Alerts(guard), name));
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Visits.Where(v => v.VisitorName.StartsWith(name)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Solo_porteria_se_conecta_y_consulta_los_avisos()
    {
        var (owner, token) = await As("propietario@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/v1/gate/alerts")).StatusCode);
        await using var resident = Hub(token);
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<HttpRequestException>(() => resident.StartAsync())).StatusCode);
        await using var anonymous = Hub(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Assert.ThrowsAsync<HttpRequestException>(() => anonymous.StartAsync())).StatusCode);
    }
}
