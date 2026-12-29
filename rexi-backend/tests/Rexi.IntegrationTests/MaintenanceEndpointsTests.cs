using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Maintenance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Tickets de mantenimiento y preventivo (openspec/changes/tickets-mantenimiento).</summary>
[Collection(ApiCollection.Name)]
public class MaintenanceEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/maintenance";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private async Task Clean(params string[] areas)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        await db.Tickets.Where(t => areas.Contains(t.Area)).ExecuteDeleteAsync();
        await db.PreventiveTasks.Where(t => areas.Contains(t.Area)).ExecuteDeleteAsync();
        await db.MaintenanceProviders.Where(p => p.Name.StartsWith("Prueba ")).ExecuteDeleteAsync();
    }

    private static MultipartFormDataContent Form(string area, string description, bool photo = false)
    {
        var form = new MultipartFormDataContent { { new StringContent(area), "area" }, { new StringContent(description), "description" } };
        if (photo) form.Add(new ByteArrayContent([0x89, 0x50, 0x4E, 0x47]) { Headers = { ContentType = new MediaTypeHeaderValue("image/png") } }, "photo", "ruido.png");
        return form;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res, HttpStatusCode expected)
    {
        Assert.Equal(expected, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> Provider(HttpClient admin, string name) =>
        await Json(await admin.PostAsJsonAsync($"{Base}/providers", new { name, specialty = "Ascensores", contact = "300 000 0000" }), HttpStatusCode.Created);

    private static string TicketId(JsonElement detail) => detail.GetProperty("ticket").GetProperty("id").GetString()!;

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));

    private async Task Sql(FormattableString sql)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Database.ExecuteSqlInterpolatedAsync(sql);
    }

    [Fact]
    public async Task Solo_la_administradora_gestiona_y_el_residente_ve_lo_suyo()
    {
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync($"{Base}/tickets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync("/api/v1/me/maintenance")).StatusCode);
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/v1/me/maintenance")).StatusCode);
    }

    [Fact]
    public async Task Solicitud_del_residente_con_foto_llega_a_la_bandeja_y_solo_la_ve_quien_la_pidio()
    {
        const string area = "Ascensor torre A (solicitud)";
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        try
        {
            var mine = await Json(await owner.PostAsync("/api/v1/me/maintenance", Form(area, "El ascensor de la torre A hace ruido", photo: true)), HttpStatusCode.Created);
            var id = mine.GetProperty("id").GetString()!;
            Assert.StartsWith("MT-", mine.GetProperty("code").GetString());
            Assert.Equal("new", mine.GetProperty("status").GetString());
            Assert.True(mine.GetProperty("hasPhoto").GetBoolean());

            var page = await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?area={Uri.EscapeDataString(area.ToUpperInvariant())}");
            var row = page.GetProperty("items").EnumerateArray().Single();
            Assert.Equal(id, row.GetProperty("id").GetString());
            Assert.False(string.IsNullOrWhiteSpace(row.GetProperty("requestedBy").GetString()));

            // La foto la ven la administración y quien la pidió; otro residente no.
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{Base}/tickets/{id}/photo")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/v1/me/maintenance/{id}/photo")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await tenant.GetAsync($"/api/v1/me/maintenance/{id}/photo")).StatusCode);
            Assert.DoesNotContain(id, await tenant.GetStringAsync("/api/v1/me/maintenance"));
            Assert.Equal(HttpStatusCode.NotFound, (await tenant.PostAsync($"/api/v1/me/maintenance/{id}/confirm", null)).StatusCode);
        }
        finally { await Clean(area); }
    }

    [Fact]
    public async Task Sin_descripcion_suficiente_o_sin_zona_responde_422_con_el_campo()
    {
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        foreach (var client in new[] { owner, admin })
        {
            var url = client == owner ? "/api/v1/me/maintenance" : $"{Base}/tickets";
            var res = await client.PostAsync(url, Form("Piscina", "corta"));
            var errors = (await Json(res, HttpStatusCode.UnprocessableEntity)).GetProperty("errors");
            Assert.True(errors.TryGetProperty("description", out _));
            var noArea = await client.PostAsync(url, Form(" ", "Una descripción suficiente"));
            Assert.True((await Json(noArea, HttpStatusCode.UnprocessableEntity)).GetProperty("errors").TryGetProperty("area", out _));
        }
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await owner.PostAsync("/api/v1/me/maintenance", new MultipartFormDataContent
        {
            { new StringContent("Piscina"), "area" }, { new StringContent("Hay una fuga en la piscina"), "description" },
            { new ByteArrayContent([1, 2]), "photo", "virus.exe" },
        })).StatusCode);
    }

    [Fact]
    public async Task Asignar_seguir_resolver_y_cerrar_deja_todo_en_la_bitacora_y_las_transiciones_invalidas_dan_409()
    {
        const string area = "Bomba de agua (flujo)";
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        try
        {
            var created = await Json(await admin.PostAsync($"{Base}/tickets", Form(area, "La bomba arranca con vibración")), HttpStatusCode.Created);
            var id = TicketId(created);
            var provider = await Provider(admin, "Prueba Bombas del Norte");
            var providerId = provider.GetProperty("id").GetString();

            // No se salta pasos: cerrar un ticket nuevo responde 409 y explica el siguiente paso.
            var skip = await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "closed" });
            Assert.Equal(HttpStatusCode.Conflict, skip.StatusCode);
            Assert.Contains("Siguiente paso", await skip.Content.ReadAsStringAsync());
            Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/tickets/{id}/assign", new { })).StatusCode);

            var assigned = await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/assign", new { providerId, note = "Visita mañana" }), HttpStatusCode.OK);
            Assert.Equal("assigned", assigned.GetProperty("ticket").GetProperty("status").GetString());
            Assert.Equal("Prueba Bombas del Norte", assigned.GetProperty("ticket").GetProperty("provider").GetString());

            await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "inProgress" }), HttpStatusCode.OK);
            // Dos cambios iguales seguidos: el segundo ya no aplica.
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "inProgress" })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Base}/tickets/{id}/assign", new { providerId })).StatusCode);

            var resolved = await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "resolved", note = "Se cambió el sello" }), HttpStatusCode.OK);
            var kinds = resolved.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("kind").GetString()).ToArray();
            Assert.Equal("created,assigned,started,resolved", string.Join(",", kinds));
            Assert.All(resolved.GetProperty("events").EnumerateArray(), e => Assert.False(string.IsNullOrEmpty(e.GetProperty("by").GetString())));

            // Deshacer vuelve un paso atrás y queda en la bitácora; dos veces seguidas, no.
            var undone = await Json(await admin.PostAsync($"{Base}/tickets/{id}/undo", null), HttpStatusCode.OK);
            Assert.Equal("inProgress", undone.GetProperty("ticket").GetProperty("status").GetString());
            Assert.Equal("undone", undone.GetProperty("events").EnumerateArray().Last().GetProperty("kind").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/tickets/{id}/undo", null)).StatusCode);
            await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "resolved" }), HttpStatusCode.OK);

            var closed = await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "closed" }), HttpStatusCode.OK);
            Assert.Equal("closed", closed.GetProperty("ticket").GetProperty("status").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Base}/tickets/{id}/notes", new { note = "Tarde" })).StatusCode);
        }
        finally { await Clean(area); }
    }

    [Fact]
    public async Task El_residente_sigue_su_solicitud_la_confirma_o_la_reabre_una_sola_vez()
    {
        const string area = "Portón vehicular (seguimiento)";
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        try
        {
            var mine = await Json(await owner.PostAsync("/api/v1/me/maintenance", Form(area, "El portón no cierra del todo")), HttpStatusCode.Created);
            var id = mine.GetProperty("id").GetString()!;
            var provider = await Provider(admin, "Prueba Portones");
            await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/assign", new { providerId = provider.GetProperty("id").GetString() }), HttpStatusCode.OK);
            await admin.PostAsJsonAsync($"{Base}/tickets/{id}/notes", new { note = "El técnico llega el martes" });

            async Task<JsonElement> Mine() => (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/maintenance")).EnumerateArray().Single(t => t.GetProperty("area").GetString() == area);

            var seen = await Mine();
            Assert.Equal("assigned", seen.GetProperty("status").GetString());
            Assert.Equal("El técnico llega el martes", seen.GetProperty("lastNote").GetString());
            // No ve al proveedor ni la bitácora completa.
            Assert.DoesNotContain("Prueba Portones", seen.GetRawText());
            // Antes de resolverse no se confirma ni se reabre.
            Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/v1/me/maintenance/{id}/confirm", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/v1/me/maintenance/{id}/reopen", null)).StatusCode);

            async Task Resolve()
            {
                await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "inProgress" });
                await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{id}/status", new { status = "resolved", note = "Quedó ajustado" }), HttpStatusCode.OK);
            }
            await Resolve();
            var resolved = await Mine();
            Assert.True(resolved.GetProperty("canConfirm").GetBoolean());
            Assert.True(resolved.GetProperty("canReopen").GetBoolean());
            Assert.Equal("Quedó ajustado", resolved.GetProperty("lastNote").GetString());

            var reopened = await Json(await owner.PostAsync($"/api/v1/me/maintenance/{id}/reopen", null), HttpStatusCode.OK);
            Assert.Equal("assigned", reopened.GetProperty("status").GetString());
            await Resolve();
            Assert.False((await Mine()).GetProperty("canReopen").GetBoolean());
            Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/v1/me/maintenance/{id}/reopen", null)).StatusCode);

            var confirmed = await Json(await owner.PostAsync($"/api/v1/me/maintenance/{id}/confirm", null), HttpStatusCode.OK);
            Assert.Equal("closed", confirmed.GetProperty("status").GetString());
        }
        finally { await Clean(area); }
    }

    [Fact]
    public async Task Proveedor_inactivo_no_se_asigna_pero_conserva_su_historial_y_la_zona_arma_el_historial()
    {
        const string area = "Ascensor torre B (historial)";
        var admin = await As("admin@ejemplo.test");
        try
        {
            var provider = await Provider(admin, "Prueba Ascensores del Norte");
            var providerId = provider.GetProperty("id").GetString()!;
            var first = TicketId(await Json(await admin.PostAsync($"{Base}/tickets", Form(area, "Primera falla del ascensor")), HttpStatusCode.Created));
            var second = TicketId(await Json(await admin.PostAsync($"{Base}/tickets", Form(area, "Segunda falla del ascensor")), HttpStatusCode.Created));
            await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{first}/assign", new { providerId }), HttpStatusCode.OK);

            var off = await Json(await admin.PostAsync($"{Base}/providers/{providerId}/deactivate", null), HttpStatusCode.OK);
            Assert.False(off.GetProperty("active").GetBoolean());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Base}/tickets/{second}/assign", new { providerId })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync($"{Base}/tickets/{second}/assign", new { providerId = Guid.NewGuid() })).StatusCode);

            // El historial de la zona conserva al proveedor aunque esté inactivo.
            var history = await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?area={Uri.EscapeDataString(area)}");
            Assert.Equal(2, history.GetProperty("total").GetInt32());
            Assert.Contains(history.GetProperty("items").EnumerateArray(), t => t.GetProperty("provider").GetString() == "Prueba Ascensores del Norte");
            Assert.Contains((await admin.GetFromJsonAsync<JsonElement>($"{Base}/areas")).EnumerateArray(), a => a.GetProperty("area").GetString() == area && a.GetProperty("tickets").GetInt32() == 2);
            var byProvider = await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?providerId={providerId}");
            Assert.Equal(first, byProvider.GetProperty("items")[0].GetProperty("id").GetString());

            await Json(await admin.PostAsync($"{Base}/providers/{providerId}/activate", null), HttpStatusCode.OK);
            await Json(await admin.PostAsJsonAsync($"{Base}/tickets/{second}/assign", new { providerId }), HttpStatusCode.OK);
            Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/providers", new { name = " ", specialty = "x", contact = "y" })).StatusCode);
        }
        finally { await Clean(area); }
    }

    [Fact]
    public async Task Preventivo_crea_un_ticket_al_llegar_la_fecha_una_sola_vez_y_calcula_la_siguiente()
    {
        const string area = "Cuarto de bombas (preventivo)";
        var admin = await As("admin@ejemplo.test");
        try
        {
            Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/preventive", new { area, description = "Revisión de bombas", every = 3, unit = "months", nextDate = Today().AddDays(-1) })).StatusCode);
            var task = await Json(await admin.PostAsJsonAsync($"{Base}/preventive", new { area, description = "Revisión de bombas", every = 3, unit = "months", nextDate = Today() }), HttpStatusCode.Created);
            var id = task.GetProperty("id").GetString()!;
            Assert.Equal("active", task.GetProperty("state").GetString());

            using (var scope = factory.Services.CreateScope())
            {
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                await sender.Send(new RunPreventiveMaintenanceCommand());
                await sender.Send(new RunPreventiveMaintenanceCommand());
            }

            var page = await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?area={Uri.EscapeDataString(area)}");
            var ticket = page.GetProperty("items").EnumerateArray().Single();
            Assert.Equal("new", ticket.GetProperty("status").GetString());
            Assert.True(ticket.GetProperty("preventive").GetBoolean());
            Assert.Equal("Revisión de bombas", ticket.GetProperty("description").GetString());
            var next = (await admin.GetFromJsonAsync<JsonElement>($"{Base}/preventive")).EnumerateArray().Single(t => t.GetProperty("id").GetString() == id);
            Assert.Equal(Today().AddMonths(3).ToString("yyyy-MM-dd"), next.GetProperty("nextDate").GetString());
        }
        finally { await Clean(area); }
    }

    [Fact]
    public async Task Pausada_o_retirada_no_crea_tickets_y_al_reanudar_no_recupera_lo_perdido()
    {
        const string area = "Planta eléctrica (pausa)";
        var admin = await As("admin@ejemplo.test");
        try
        {
            var task = await Json(await admin.PostAsJsonAsync($"{Base}/preventive", new { area, description = "Prueba de arranque", every = 7, unit = "days", nextDate = Today() }), HttpStatusCode.Created);
            var id = Guid.Parse(task.GetProperty("id").GetString()!);
            Assert.Equal("paused", (await Json(await admin.PostAsync($"{Base}/preventive/{id}/pause", null), HttpStatusCode.OK)).GetProperty("state").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/preventive/{id}/pause", null)).StatusCode);
            await Sql($"UPDATE maintenance.preventive_tasks SET next_date = {Today().AddDays(-3)} WHERE id = {id}");

            using (var scope = factory.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunPreventiveMaintenanceCommand());
            Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?area={Uri.EscapeDataString(area)}")).GetProperty("total").GetInt32());

            var resumed = await Json(await admin.PostAsync($"{Base}/preventive/{id}/resume", null), HttpStatusCode.OK);
            Assert.Equal("active", resumed.GetProperty("state").GetString());
            Assert.True(DateOnly.Parse(resumed.GetProperty("nextDate").GetString()!) >= Today());

            Assert.Equal("retired", (await Json(await admin.PostAsync($"{Base}/preventive/{id}/retire", null), HttpStatusCode.OK)).GetProperty("state").GetString());
            await Sql($"UPDATE maintenance.preventive_tasks SET next_date = {Today()} WHERE id = {id}");
            using (var scope = factory.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunPreventiveMaintenanceCommand());
            Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?area={Uri.EscapeDataString(area)}")).GetProperty("total").GetInt32());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"{Base}/preventive/{id}", new { area, description = "Otra", every = 1, unit = "days", nextDate = Today() })).StatusCode);
        }
        finally { await Clean(area); }
    }

    [Fact]
    public async Task Siete_dias_antes_avisa_una_sola_vez()
    {
        const string area = "Tanque de agua (aviso)";
        var admin = await As("admin@ejemplo.test");
        try
        {
            var task = await Json(await admin.PostAsJsonAsync($"{Base}/preventive", new { area, description = "Lavado del tanque", every = 6, unit = "months", nextDate = Today().AddDays(7) }), HttpStatusCode.Created);
            var id = Guid.Parse(task.GetProperty("id").GetString()!);
            async Task<DateOnly?> Notice()
            {
                using var scope = factory.Services.CreateScope();
                return (await scope.ServiceProvider.GetRequiredService<RexiDbContext>().PreventiveTasks.AsNoTracking().FirstAsync(t => t.Id == id)).NoticeFor;
            }
            Assert.Null(await Notice());
            using (var scope = factory.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunPreventiveMaintenanceCommand());
            Assert.Equal(Today().AddDays(7), await Notice());
            // El aviso no crea ticket: todavía no es la fecha.
            Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>($"{Base}/tickets?area={Uri.EscapeDataString(area)}")).GetProperty("total").GetInt32());
        }
        finally { await Clean(area); }
    }
}
