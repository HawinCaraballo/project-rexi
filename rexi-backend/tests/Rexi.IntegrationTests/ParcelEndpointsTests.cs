using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Parcels;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ParcelEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<Dictionary<string, string>> Units(HttpClient guard) =>
        (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/units")).EnumerateArray()
            .ToDictionary(u => u.GetProperty("label").GetString()!, u => u.GetProperty("id").GetString()!);

    private static object Code(string unitId, string code, string? receivedBy) => new { unitId, method = "code", code, receivedBy };

    [Fact]
    public async Task Portería_entrega_con_código_y_documento_y_el_residente_ve_su_código()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var units = await Units(guard);
        var a103 = units["A-103"];
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/v1/gate/parcels")).StatusCode);

        // CU-1.07.02: por entregar, de todos los turnos; nunca trae el código de retiro (CU-1.07.04-05).
        var raw = await guard.GetStringAsync("/api/v1/gate/parcels?view=pending");
        Assert.DoesNotContain("4821", raw);
        var pending = JsonDocument.Parse(raw).RootElement.EnumerateArray().ToList();
        Assert.Equal(2, pending.Count(p => p.GetProperty("unit").GetString() == "A-103"));
        Assert.True(pending.Single(p => p.GetProperty("unit").GetString() == "A-404").GetProperty("reminded").GetBoolean());
        Assert.Contains((await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/parcels?view=deliveredToday")).EnumerateArray(),
            p => p.GetProperty("delivered").GetProperty("to").GetString() == "Sofía Castro");
        Assert.True((await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/summary")).GetProperty("parcelsPending").GetInt32() >= 5);

        // CU-1.07.03: el residente ve sus 2 encomiendas y el código.
        var mine = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/parcels");
        Assert.Equal(2, mine.GetProperty("pending").GetArrayLength());
        Assert.Equal("4821", mine.GetProperty("pickupCode").GetString());

        // CU-1.07.04: código equivocado, falta quién recibe, y entrega de las 2.
        var unit = await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/parcels/units/{a103}");
        Assert.Equal(2, unit.GetProperty("pending").GetInt32());
        Assert.Equal(3, unit.GetProperty("attemptsLeft").GetInt32());
        var wrong = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", Code(a103, "1111", "Andrea Pineda"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrong.StatusCode);
        Assert.Contains("El código no coincide. Quedan 2 intentos", await wrong.Content.ReadAsStringAsync());
        var noName = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", Code(a103, "4821", " "));
        Assert.Contains("Escribe el nombre de quien recibe", await noName.Content.ReadAsStringAsync());
        var ok = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", Code(a103, "4821", "Andrea Pineda"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var delivery = await ok.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, delivery.GetProperty("count").GetInt32());
        Assert.Equal(0, (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/parcels")).GetProperty("pending").GetArrayLength());
        var log = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/log");
        Assert.Contains(log.EnumerateArray(), e => e.GetProperty("kind").GetString() == "parcel" && e.GetProperty("who").GetString() == "Andrea Pineda | Con código");

        // Deshacer: vuelven a «Por entregar».
        Assert.Equal(HttpStatusCode.NoContent, (await guard.PostAsync($"/api/v1/gate/parcels/deliveries/{delivery.GetProperty("id").GetString()}/undo", null)).StatusCode);
        Assert.Equal(2, (await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/parcels/units/{a103}")).GetProperty("pending").GetInt32());

        // CU-1.07.05: con documento de un residente de la unidad.
        var person = (await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/parcels/units/{a103}")).GetProperty("people")[0];
        var personId = person.GetProperty("id").GetString();
        var name = person.GetProperty("name").GetString();
        var badDoc = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", new { unitId = a103, method = "document", personId, document = "12345678" });
        Assert.Contains("El documento no coincide con el de ese residente", await badDoc.Content.ReadAsStringAsync());
        var noPerson = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", new { unitId = a103, method = "document", document = "12345678" });
        Assert.Contains("Elige quién recibe", await noPerson.Content.ReadAsStringAsync());
        string document;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var id = Guid.Parse(personId!);
            document = (await db.Residents.Where(r => r.Id == id).Select(r => r.Document).FirstOrDefaultAsync())
                       ?? await db.HouseholdMembers.Where(m => m.Id == id).Select(m => m.Document).FirstAsync();
        }
        var byDoc = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", new { unitId = a103, method = "document", personId, document });
        Assert.Equal(HttpStatusCode.OK, byDoc.StatusCode);
        Assert.Equal(name, (await byDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("receivedBy").GetString());
        Assert.Contains((await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/parcels?view=deliveredToday")).EnumerateArray(),
            p => p.GetProperty("delivered").GetProperty("method").GetString() == "document");
    }

    [Fact]
    public async Task Sin_unidad_se_asigna_y_el_código_se_bloquea_tras_3_intentos()
    {
        var guard = await As("porteria@ejemplo.test");
        var units = await Units(guard);

        // CU-1.07.01: sin unidad pide a quién va dirigida.
        var missing = await guard.PostAsync("/api/v1/gate/parcels", new MultipartFormDataContent { { new StringContent("package"), "kind" } });
        Assert.Contains("Escribe a quién va dirigida", await missing.Content.ReadAsStringAsync());
        var form = new MultipartFormDataContent { { new StringContent("envelope"), "kind" }, { new StringContent("Mario P."), "recipient" }, { new StringContent("Banco Ficticio"), "sender" } };
        var created = await (await guard.PostAsync("/api/v1/gate/parcels", form)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Banco Ficticio", created.GetProperty("sender").GetString());
        var id = created.GetProperty("id").GetString();
        Assert.Contains((await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/parcels?view=unassigned")).EnumerateArray(), p => p.GetProperty("id").GetString() == id);

        // CU-1.07.06: asignar la unidad.
        var noUnit = await guard.PutAsJsonAsync($"/api/v1/gate/parcels/{id}/unit", new { unitId = (string?)null });
        Assert.Contains("Elige la unidad", await noUnit.Content.ReadAsStringAsync());
        var assigned = await (await guard.PutAsJsonAsync($"/api/v1/gate/parcels/{id}/unit", new { unitId = units["B-201"] })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("B-201", assigned.GetProperty("unit").GetString());

        // CU-1.07.07: a los 3 días, recordatorio registrado; sigue por entregar.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var pid = Guid.Parse(id!);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE parcels.parcels SET arrived_at = now() - interval '4 days' WHERE id = {pid}");
            Assert.True(await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SendParcelRemindersCommand()) >= 1);
        }
        var b201 = (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/parcels?view=pending")).EnumerateArray().Single(p => p.GetProperty("id").GetString() == id);
        Assert.True(b201.GetProperty("reminded").GetBoolean());

        // Tres códigos equivocados: el código de la unidad se bloquea y solo se entrega con documento (Supuesto M12).
        var unit = units["B-201"];
        await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", Code(unit, "0000", "X"));
        var second = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", Code(unit, "0000", "X"));
        Assert.Contains("Queda 1 intento", await second.Content.ReadAsStringAsync());
        var third = await guard.PostAsJsonAsync("/api/v1/gate/parcels/deliveries", Code(unit, "0000", "X"));
        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        var problem = await third.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("codigo-bloqueado", problem.GetProperty("code").GetString());
        Assert.Equal("El código de B-201 quedó bloqueado tras 3 intentos. Entrega solo con documento.", problem.GetProperty("title").GetString());
        Assert.True((await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/parcels/units/{unit}")).GetProperty("codeLocked").GetBoolean());
    }
}
