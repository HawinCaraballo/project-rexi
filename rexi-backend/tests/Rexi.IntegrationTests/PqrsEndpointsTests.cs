using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Pqrs;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>E08 › CU-1.08.05 a .08: radicar, bandeja, responder, confirmar, reabrir una vez y cierre automático.</summary>
[Collection(ApiCollection.Name)]
public class PqrsEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Inbox = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/pqrs";
    private const string Mine = "/api/v1/me/pqrs";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<string> File(HttpClient c, string text = "La reja del parque infantil tiene una punta suelta desde el lunes.", string? linkedTo = null)
    {
        var res = await c.PostAsJsonAsync(Mine, new { type = "petition", category = "maintenance", text, linkedToId = linkedTo });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await Json(res);
        Assert.Matches(@"^PQRS-\d{4}-\d{3}$", body.GetProperty("number").GetString());
        return body.GetProperty("id").GetString()!;
    }

    private static async Task<JsonElement> Detail(HttpClient c, string url) => await c.GetFromJsonAsync<JsonElement>(url);

    [Fact]
    public async Task Radicar_responder_reabrir_una_vez_y_confirmar()
    {
        var admin = await As("admin@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync(Inbox)).StatusCode);

        // Validaciones con la llave del campo.
        var bad = await tenant.PostAsJsonAsync(Mine, new { text = "ruido" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        var errors = (await Json(bad)).GetProperty("errors");
        Assert.Equal("Elige el tipo", errors.GetProperty("type")[0].GetString());
        Assert.Equal("Elige la categoría", errors.GetProperty("category")[0].GetString());
        Assert.Equal("Cuenta qué pasa, con al menos una frase", errors.GetProperty("text")[0].GetString());

        var id = await File(tenant);
        var row = (await tenant.GetFromJsonAsync<JsonElement>(Mine)).EnumerateArray().Single(p => p.GetProperty("id").GetString() == id);
        Assert.Equal("received", row.GetProperty("status").GetString());
        Assert.Equal(15, row.GetProperty("deadline").GetProperty("left").GetInt32());

        // Llega a la bandeja y la administradora la deja en trámite sin nota, luego responde.
        Assert.Contains((await admin.GetFromJsonAsync<JsonElement>(Inbox)).EnumerateArray(), p => p.GetProperty("id").GetString() == id);
        var empty = await admin.PostAsJsonAsync($"{Inbox}/{id}/answer", new { text = " " });
        Assert.Equal("Escribe la respuesta", (await Json(empty)).GetProperty("errors").GetProperty("text")[0].GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{Inbox}/{id}/note", new { text = (string?)null })).StatusCode);
        Assert.Equal("inProgress", (await Detail(admin, $"{Inbox}/{id}")).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{Inbox}/{id}/answer", new { text = "Mañana la arreglamos." })).StatusCode);
        var answered = await Detail(tenant, $"{Mine}/{id}");
        Assert.Equal("answered", answered.GetProperty("status").GetString());
        Assert.Equal("Carolina Ruiz", answered.GetProperty("events").EnumerateArray().Last().GetProperty("by").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Inbox}/{id}/answer", new { text = "Otra vez" })).StatusCode);

        // Reabrir pide contar qué quedó pendiente y vuelve con plazo nuevo.
        var noText = await tenant.PostAsJsonAsync($"{Mine}/{id}/reopen", new { text = "" });
        Assert.Equal("Cuenta qué quedó pendiente", (await Json(noText)).GetProperty("errors").GetProperty("text")[0].GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await tenant.PostAsJsonAsync($"{Mine}/{id}/reopen", new { text = "Sigue suelta." })).StatusCode);
        var reopened = await Detail(admin, $"{Inbox}/{id}");
        Assert.Equal("received", reopened.GetProperty("status").GetString());
        Assert.True(reopened.GetProperty("reopened").GetBoolean());

        // La segunda vez no se puede reabrir: se crea una nueva enlazada.
        await admin.PostAsJsonAsync($"{Inbox}/{id}/answer", new { text = "Ya quedó." });
        Assert.Equal(HttpStatusCode.Conflict, (await tenant.PostAsJsonAsync($"{Mine}/{id}/reopen", new { text = "No quedó." })).StatusCode);
        var linked = await File(tenant, "La reja volvió a soltarse esta mañana.", id);
        Assert.Equal((await Detail(tenant, $"{Mine}/{id}")).GetProperty("number").GetString(),
            (await Detail(tenant, $"{Mine}/{linked}")).GetProperty("linkedTo").GetString());

        // Confirmar la cierra; deshacer la devuelve a respondida.
        Assert.Equal(HttpStatusCode.NoContent, (await tenant.PostAsync($"{Mine}/{id}/confirm", null)).StatusCode);
        Assert.Equal("resident", (await Detail(admin, $"{Inbox}/{id}")).GetProperty("closure").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await tenant.DeleteAsync($"{Mine}/{id}/confirm")).StatusCode);
        Assert.Equal("answered", (await Detail(tenant, $"{Mine}/{id}")).GetProperty("status").GetString());

        // Privada: el propietario de otra unidad no la ve.
        var other = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync($"{Mine}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Se_cierra_sola_a_los_5_dias_de_la_respuesta()
    {
        var admin = await As("admin@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var id = await File(tenant, "El bombillo de la escalera de la Torre A no prende.");
        await admin.PostAsJsonAsync($"{Inbox}/{id}/answer", new { text = "Lo cambiamos hoy." });

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var p = await db.PqrsCases.SingleAsync(x => x.Id == Guid.Parse(id));
            p.AnsweredAt = DateTimeOffset.UtcNow.AddDays(-6);
            await db.SaveChangesAsync();
            Assert.True(await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunPqrsDeadlinesCommand()) >= 1);
        }
        var closed = await Detail(admin, $"{Inbox}/{id}");
        Assert.Equal("closed", closed.GetProperty("status").GetString());
        Assert.Equal("automatic", closed.GetProperty("closure").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await tenant.PostAsync($"{Mine}/{id}/confirm", null)).StatusCode);
    }
}
