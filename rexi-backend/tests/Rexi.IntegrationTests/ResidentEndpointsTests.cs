using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ResidentEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/residents";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<JsonElement[]> Items(HttpClient c, string query) =>
        (await c.GetFromJsonAsync<JsonElement>($"{Base}?pageSize=100&{query}")).GetProperty("items").EnumerateArray().ToArray();

    private static string[] Names(JsonElement[] rows) => rows.Select(r => r.GetProperty("name").GetString()!).ToArray();

    [Fact]
    public async Task El_directorio_busca_y_filtra_por_cuenta()
    {
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("propietario@ejemplo.test")).GetAsync(Base)).StatusCode);

        var todos = await Items(admin, "");
        Assert.Equal("invited", todos.First(r => r.GetProperty("name").GetString() == "Tomás Galeano Peña").GetProperty("account").GetString());
        var veronica = todos.First(r => r.GetProperty("name").GetString() == "Verónica Alean Medina");
        Assert.Equal("expired", veronica.GetProperty("account").GetString());
        Assert.Equal("B-503", veronica.GetProperty("unit").GetString());

        var sinActivar = Names(await Items(admin, "account=notActivated"));
        Assert.Contains("Tomás Galeano Peña", sinActivar);
        Assert.Contains("Verónica Alean Medina", sinActivar);
        Assert.DoesNotContain("Alejandro Sierra Banda", sinActivar);
        Assert.Contains("Emilio Paternina Cruz", Names(await Items(admin, "account=noAccount")));
        Assert.Equal(["Paola Andrea Cantillo"], Names(await Items(admin, "account=retired")));
        foreach (var q in new[] { "alejandro", "A-103", "9900000103" })
            Assert.Contains("Alejandro Sierra Banda", Names(await Items(admin, $"q={q}")));
        Assert.Empty(await Items(admin, "q=Zuleta"));

        var unidades = await admin.GetFromJsonAsync<JsonElement>($"{Base}/units");
        Assert.Equal("Alejandro Sierra Banda", unidades.EnumerateArray().First(u => u.GetProperty("label").GetString() == "A-103").GetProperty("owner").GetString());
    }

    [Fact]
    public async Task Registrar_propietarios_e_invitar()
    {
        var admin = await As("admin@ejemplo.test");
        var units = (await admin.GetFromJsonAsync<JsonElement>($"{Base}/units")).EnumerateArray()
            .ToDictionary(u => u.GetProperty("label").GetString()!, u => u.GetProperty("id").GetString()!);

        // Obligatorios.
        var vacio = await admin.PostAsJsonAsync(Base, new { name = "", unitIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, vacio.StatusCode);
        var errores = (await vacio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Escribe el correo o marca que no tiene", errores.GetProperty("email")[0].GetString());
        Assert.Equal("Elige al menos una unidad", errores.GetProperty("unitIds")[0].GetString());
        var malo = await admin.PostAsJsonAsync(Base, new { name = "X", document = "CC 1", phone = "1", email = "andres.lugo@example", unitIds = new[] { units["B-504"] } });
        Assert.Equal("Revisa el correo. Le falta algo, como nombre@correo.com", (await malo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("email")[0].GetString());

        // Con correo: invitado. Un reintento con la misma llave no lo repite.
        var llave = Guid.NewGuid();
        var nuevo = new { requestId = llave, name = "Andrés Felipe Lugo", document = "CC 9900000600", phone = "300 000 0600", email = "Andres.Lugo@example.com", unitIds = new[] { units["B-504"] }, livesInUnit = true };
        var creado = await (await admin.PostAsJsonAsync(Base, nuevo)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invited", creado.GetProperty("outcome").GetString());
        Assert.Equal("andres.lugo@example.com", creado.GetProperty("email").GetString());
        var otraVez = await (await admin.PostAsJsonAsync(Base, nuevo)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(creado.GetProperty("residentId").GetString(), otraVez.GetProperty("residentId").GetString());
        Assert.Single(await Items(admin, "q=9900000600"));

        // Sin correo: sin cuenta.
        var sinCorreo = await (await admin.PostAsJsonAsync(Base, new { name = "Rosa Elena Galván", document = "CC 9900000300", phone = "300 000 0300", noEmail = true, unitIds = new[] { units["B-502"] } }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("noAccount", sinCorreo.GetProperty("outcome").GetString());

        // Correo con cuenta: la unidad se agrega a esa cuenta.
        var match = await admin.GetFromJsonAsync<JsonElement>($"{Base}/by-email?email=propietario@ejemplo.test");
        Assert.Equal("Alejandro Sierra Banda", match.GetProperty("name").GetString());
        Assert.Equal("A-103", match.GetProperty("unit").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.GetAsync($"{Base}/by-email?email=nadie@example.com")).StatusCode);
        var agregada = await (await admin.PostAsJsonAsync(Base, new { name = "A", document = "CC 1", phone = "1", email = "propietario@ejemplo.test", unitIds = new[] { units["B-104"] } }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("added", agregada.GetProperty("outcome").GetString());
        Assert.Equal(["B-104"], agregada.GetProperty("units").EnumerateArray().Select(u => u.GetString()!).ToArray());
        var ficha = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{agregada.GetProperty("residentId").GetString()}");
        Assert.Equal("active", ficha.GetProperty("account").GetString());
        Assert.Contains("B-104", ficha.GetProperty("otherUnits").EnumerateArray().Select(u => u.GetString()));
        Assert.Contains(ficha.GetProperty("housemates").EnumerateArray(), h => h.GetProperty("name").GetString() == "Laura Méndez Ortiz");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{ficha.GetProperty("id").GetString()}/invitation", null)).StatusCode);
    }

    [Fact]
    public async Task La_ficha_reenvia_y_corrige_el_correo()
    {
        var admin = await As("admin@ejemplo.test");
        var id = (await Items(admin, "q=Verónica"))[0].GetProperty("id").GetString();
        var ficha = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}");
        Assert.Equal("expired", ficha.GetProperty("account").GetString());
        Assert.Equal("B-503", ficha.GetProperty("unit").GetString());

        var enviada = await (await admin.PostAsync($"{Base}/{id}/invitation", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("veronica.alean@example.com", enviada.GetProperty("email").GetString());
        Assert.Equal("invited", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}")).GetProperty("account").GetString());

        var tomas = (await Items(admin, "q=Tomás"))[0].GetProperty("id").GetString();
        var ocupado = await admin.PutAsJsonAsync($"{Base}/{tomas}/email", new { email = "propietario@ejemplo.test" });
        Assert.Equal(HttpStatusCode.Conflict, ocupado.StatusCode);
        Assert.Equal("Ya lo usa Alejandro Sierra Banda (A-103)", (await ocupado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PutAsJsonAsync($"{Base}/{tomas}/email", new { email = "" })).StatusCode);
        var corregido = await (await admin.PutAsJsonAsync($"{Base}/{tomas}/email", new { email = "tomas.galeano.p@example.com" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("tomas.galeano.p@example.com", corregido.GetProperty("email").GetString());

        // Sin cuenta: «Invitar por correo».
        var emilio = (await Items(admin, "q=Emilio"))[0].GetProperty("id").GetString();
        Assert.Equal("noEmail", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{emilio}")).GetProperty("noAccountReason").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{emilio}/invitation", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"{Base}/{emilio}/email", new { email = "emilio.paternina@example.com" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/{Guid.NewGuid()}")).StatusCode);
    }
}
