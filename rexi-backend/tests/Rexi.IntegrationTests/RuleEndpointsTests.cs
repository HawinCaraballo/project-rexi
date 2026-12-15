using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>E09 › CU-1.09.01 a .05: ver reglas, activar con confirmaciones, cambiar un parámetro e historial.</summary>
[Collection(ApiCollection.Name)]
public class RuleEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Url = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/rules";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static JsonElement Rule(JsonElement rules, string id) =>
        rules.GetProperty("rules").EnumerateArray().Single(r => r.GetProperty("id").GetString() == id);

    private static async Task<string> Error(HttpResponseMessage res, string key)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty(key)[0].GetString()!;
    }

    [Fact]
    public async Task Reglas_con_confirmaciones_parametros_e_historial()
    {
        var admin = await As("admin@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync(Url)).StatusCode);

        // Valores de partida del prototipo: las de riesgo legal vienen apagadas.
        var rules = await admin.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal(10, rules.GetProperty("rules").GetArrayLength());
        Assert.False(Rule(rules, "bloquear-visitantes").GetProperty("active").GetBoolean());
        Assert.Equal("high", Rule(rules, "bloquear-visitantes").GetProperty("risk").GetString());
        Assert.True(Rule(rules, "bloquear-reservas").GetProperty("active").GetBoolean());
        Assert.Equal(6, Rule(rules, "cupo-visitantes").GetProperty("value").GetInt32());

        // Riesgo alto sin confirmar el reglamento: el servidor no la activa.
        Assert.Equal("Confirma que el reglamento la prevé",
            await Error(await admin.PatchAsJsonAsync($"{Url}/bloquear-visitantes", new { active = true }), "confirmBylaws"));
        Assert.Equal("Confirma la autorización de los residentes",
            await Error(await admin.PatchAsJsonAsync($"{Url}/nota-mora-porteria", new { active = true, confirmBylaws = true }), "confirmAuthorization"));
        var on = await admin.PatchAsJsonAsync($"{Url}/bloquear-visitantes", new { active = true, confirmBylaws = true });
        Assert.Equal(HttpStatusCode.OK, on.StatusCode);
        Assert.True((await on.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("active").GetBoolean());

        // Parámetro: solo las opciones del catálogo.
        Assert.Equal("Elige una de las opciones", await Error(await admin.PatchAsJsonAsync($"{Url}/cupo-visitantes", new { value = 7 }), "value"));
        Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Url}/cupo-visitantes", new { value = 8 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PatchAsJsonAsync($"{Url}/no-existe", new { active = true })).StatusCode);

        // Historial: lo más reciente primero, con nombre de quien cambió.
        var history = (await admin.GetFromJsonAsync<JsonElement>($"{Url}/history")).EnumerateArray().ToList();
        Assert.Equal("Cupos de parqueadero para visitantes", history[0].GetProperty("rule").GetString());
        Assert.Equal("De 6 cupos a 8 cupos", history[0].GetProperty("change").GetString());
        Assert.Equal("Carolina Ruiz", history[0].GetProperty("by").GetString());
        Assert.Equal("Activada", history[1].GetProperty("change").GetString());

        // Deshacer es volver al valor anterior, y también queda en el historial.
        Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Url}/cupo-visitantes", new { value = 6 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Url}/bloquear-visitantes", new { active = false })).StatusCode);
        var after = await admin.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal(6, Rule(after, "cupo-visitantes").GetProperty("value").GetInt32());
        Assert.False(Rule(after, "bloquear-visitantes").GetProperty("active").GetBoolean());
        Assert.Equal("Desactivada", (await admin.GetFromJsonAsync<JsonElement>($"{Url}/history"))[0].GetProperty("change").GetString());
    }
}
