using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class VehicleEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static MultipartFormDataContent Form(string type, string plate, string brand = "Mazda", string color = "Rojo", bool card = true, bool otherFormat = false)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(type), "type" },
            { new StringContent(plate), "plate" },
            { new StringContent(brand), "brand" },
            { new StringContent(color), "color" },
            { new StringContent(otherFormat ? "true" : "false"), "otherFormat" },
        };
        if (card)
        {
            var file = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xE0]);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(file, "card", "tarjeta.jpg");
        }
        return form;
    }

    [Fact]
    public async Task El_residente_registra_ve_y_retira_sus_vehiculos()
    {
        // CU-1.03.01: el propietario de ejemplo vive en A-103; la placa se guarda limpia y queda por aprobar.
        var owner = await As("propietario@ejemplo.test");
        var res = await owner.PostAsync("/api/v1/me/vehicles", Form("car", "mnp 382"));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var car = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("MNP382", car.GetProperty("plate").GetString());
        Assert.Equal("pendingApproval", car.GetProperty("status").GetString());

        // CU-1.03.01-04: la placa activa no se repite en la unidad, aunque la registre otro residente de la misma.
        var tenant = await As("arrendatario@ejemplo.test");
        var repeated = await tenant.PostAsync("/api/v1/me/vehicles", Form("car", "MNP-382"));
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        Assert.Contains("Ya registraste esta placa", await repeated.Content.ReadAsStringAsync());

        // CU-1.03.01-02 y -03: formato según el tipo y campos obligatorios.
        async Task Rejects(MultipartFormDataContent form, string message)
        {
            var r = await owner.PostAsync("/api/v1/me/vehicles", form);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
            Assert.Contains(message, await r.Content.ReadAsStringAsync());
        }
        await Rejects(Form("car", "MNP38"), "Escríbela como ABC123: tres letras y tres números");
        await Rejects(Form("motorcycle", "MNP382"), "Escríbela como ABC12D: tres letras y dos números y una letra");
        await Rejects(Form("car", ""), "Escribe la placa");
        await Rejects(Form("car", "MNP383", brand: ""), "Escribe la marca");
        await Rejects(Form("car", "MNP383", card: false), "Sube la foto de la tarjeta de propiedad");

        // CU-1.03.01-05: otro formato se acepta y llega con su alerta.
        var other = await (await owner.PostAsync("/api/v1/me/vehicles", Form("car", "CD0412", "Toyota", "Blanco", otherFormat: true)))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("otherFormat", other.GetProperty("alerts").EnumerateArray().Select(a => a.GetString()));

        // CU-1.03.02: lo más reciente arriba; el arrendatario ve los de su unidad.
        var mine = await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/vehicles");
        Assert.Equal("103", mine.GetProperty("number").GetString());
        Assert.Equal(["CD0412", "MNP382"], mine.GetProperty("vehicles").EnumerateArray().Select(v => v.GetProperty("plate").GetString()!).Take(2).ToArray());

        // CU-1.03.05: lo pendiente se retira (se borra) y no se da de baja.
        var id = other.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/v1/me/vehicles/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/v1/me/vehicles/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.DeleteAsync($"/api/v1/me/vehicles/{id}")).StatusCode);

        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/v1/me/vehicles")).StatusCode);
    }
}
