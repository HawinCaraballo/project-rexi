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

    [Fact]
    public async Task La_administradora_revisa_aprueba_rechaza_y_da_de_baja()
    {
        // A-103 empieza sin vehículos activos: así las alertas de esta prueba no dependen de las demás.
        var owner = await As("propietario@ejemplo.test");
        foreach (var v in (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/vehicles")).GetProperty("vehicles").EnumerateArray())
        {
            var vid = v.GetProperty("id").GetString();
            if (v.GetProperty("status").GetString() == "pendingApproval") await owner.DeleteAsync($"/api/v1/me/vehicles/{vid}");
        }
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString();
        var url = $"/api/v1/complexes/{id}/vehicles";
        foreach (var v in (await admin.GetFromJsonAsync<JsonElement>($"{url}?view=approved&pageSize=100")).GetProperty("items").EnumerateArray())
            if (v.GetProperty("number").GetString() == "103") await admin.PostAsync($"{url}/{v.GetProperty("id").GetString()}/deactivate", null);

        var clean = await (await owner.PostAsync("/api/v1/me/vehicles", Form("car", "LPK236"))).Content.ReadFromJsonAsync<JsonElement>();
        var flagged = await (await owner.PostAsync("/api/v1/me/vehicles", Form("car", "CD0412", "Toyota", "Blanco", otherFormat: true))).Content.ReadFromJsonAsync<JsonElement>();
        var cleanId = clean.GetProperty("id").GetString();
        var flaggedId = flagged.GetProperty("id").GetString();

        // CU-1.03.06: por aprobar, del más antiguo al más reciente, con unidad y residente; «Con alertas» filtra.
        var pending = (await admin.GetFromJsonAsync<JsonElement>($"{url}?view=pending&pageSize=100")).GetProperty("items").EnumerateArray().ToList();
        var mine = pending.Where(v => v.GetProperty("number").GetString() == "103").Select(v => v.GetProperty("plate").GetString()!).ToList();
        Assert.Equal(["LPK236", "CD0412"], mine);
        Assert.False(string.IsNullOrEmpty(pending.First(v => v.GetProperty("plate").GetString() == "LPK236").GetProperty("residentName").GetString()));
        var alerts = (await admin.GetFromJsonAsync<JsonElement>($"{url}?view=alerts&pageSize=100")).GetProperty("items").EnumerateArray().Select(v => v.GetProperty("id").GetString()).ToList();
        Assert.Contains(flaggedId, alerts);
        Assert.DoesNotContain(cleanId, alerts);
        Assert.True((await admin.GetFromJsonAsync<JsonElement>($"{url}/summary")).GetProperty("pending").GetInt32() >= 2);

        // CU-1.03.08: el lote aprueba solo lo que no tiene alertas; repetirlo no cambia nada.
        var batch = await (await admin.PostAsJsonAsync($"{url}/approve-batch", new { ids = new[] { cleanId, flaggedId } })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([cleanId!], batch.GetProperty("approved").EnumerateArray().Select(x => x.GetString()!).ToArray());
        Assert.Equal(flaggedId, batch.GetProperty("failed")[0].GetProperty("id").GetString());
        var again = await (await admin.PostAsJsonAsync($"{url}/approve-batch", new { ids = new[] { cleanId } })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, again.GetProperty("failed").GetArrayLength());

        // CU-1.03.07: la tarjeta solo la ve la administradora; rechazar pide motivo; deshacer y aprobar.
        var detail = await admin.GetFromJsonAsync<JsonElement>($"{url}/{flaggedId}");
        Assert.True(detail.GetProperty("hasCard").GetBoolean());
        var card = await admin.GetAsync($"{url}/{flaggedId}/card");
        Assert.Equal("image/jpeg", card.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync($"{url}/{flaggedId}/card")).StatusCode);

        var noReason = await admin.PostAsJsonAsync($"{url}/{flaggedId}/reject", new { reason = "" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noReason.StatusCode);
        Assert.Contains("Elige el motivo", await noReason.Content.ReadAsStringAsync());
        var rejected = await (await admin.PostAsJsonAsync($"{url}/{flaggedId}/reject", new { reason = "La foto de la tarjeta de propiedad no se lee" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("rejected", rejected.GetProperty("vehicle").GetProperty("status").GetString());
        Assert.True(rejected.GetProperty("canUndo").GetBoolean());
        var seen = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/vehicles")).GetProperty("vehicles").EnumerateArray().First(v => v.GetProperty("id").GetString() == flaggedId);
        Assert.Equal("La foto de la tarjeta de propiedad no se lee", seen.GetProperty("rejectionReason").GetString());

        var undone = await (await admin.PostAsync($"{url}/{flaggedId}/undo", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pendingApproval", undone.GetProperty("vehicle").GetProperty("status").GetString());
        var approved = await (await admin.PostAsync($"{url}/{flaggedId}/approve", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("approved", approved.GetProperty("vehicle").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{url}/{flaggedId}/approve", null)).StatusCode);

        // CU-1.03.09: la administradora da de baja lo aprobado.
        var off = await (await admin.PostAsync($"{url}/{cleanId}/deactivate", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("deactivated", off.GetProperty("vehicle").GetProperty("status").GetString());
        Assert.Equal("admin", off.GetProperty("deactivatedBy").GetString());

        // El residente da de baja su vehículo aprobado (CU-1.03.05).
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/v1/me/vehicles/{flaggedId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task El_residente_corrige_un_rechazado_y_edita_un_aprobado()
    {
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString();
        var url = $"/api/v1/complexes/{id}/vehicles";

        // CU-1.03.03-01: el motivo fue la foto, así que corregir pide una foto nueva.
        var a = await (await owner.PostAsync("/api/v1/me/vehicles", Form("car", "RTY518"))).Content.ReadFromJsonAsync<JsonElement>();
        var aId = a.GetProperty("id").GetString();
        await admin.PostAsJsonAsync($"{url}/{aId}/reject", new { reason = "La foto de la tarjeta de propiedad no se lee" });
        var sinFoto = await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY518", card: false));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sinFoto.StatusCode);
        Assert.Contains("Sube una foto nueva. La anterior fue rechazada", await sinFoto.Content.ReadAsStringAsync());
        var corregido = await (await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY518"))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pendingApproval", corregido.GetProperty("status").GetString());
        var detalle = await admin.GetFromJsonAsync<JsonElement>($"{url}/{aId}");
        Assert.Equal("La foto de la tarjeta de propiedad no se lee", detalle.GetProperty("correctedReason").GetString());

        // CU-1.03.03-02: el motivo fue la placa; se corrige sin foto nueva.
        await admin.PostAsJsonAsync($"{url}/{aId}/reject", new { reason = "La placa no coincide con la tarjeta" });
        var placa = await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY519", card: false));
        Assert.Equal(HttpStatusCode.OK, placa.StatusCode);

        // CU-1.03.04: solo el color lo deja aprobado; la placa lo devuelve a revisión.
        await admin.PostAsync($"{url}/{aId}/approve", null);
        var color = await (await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY519", "Mazda", "Negro", card: false))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("approved", color.GetProperty("status").GetString());
        Assert.Equal("Negro", color.GetProperty("color").GetString());
        var otra = await (await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY520", "Mazda", "Negro", card: false))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pendingApproval", otra.GetProperty("status").GetString());
        Assert.Equal("RTY520", otra.GetProperty("plate").GetString());
        // Retirar ese cambio lo deja aprobado con la placa anterior; editarlo de nuevo lo vuelve a mandar a revisión.
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/v1/me/vehicles/{aId}")).StatusCode);
        var vuelto = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/vehicles")).GetProperty("vehicles").EnumerateArray().First(v => v.GetProperty("id").GetString() == aId);
        Assert.Equal("RTY519", vuelto.GetProperty("plate").GetString());
        Assert.Equal("approved", vuelto.GetProperty("status").GetString());
        await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY520", "Mazda", "Negro", card: false));

        // Uno por aprobar se edita y sigue por aprobar; uno dado de baja ya no.
        var pendiente = await (await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY521", card: false))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pendingApproval", pendiente.GetProperty("status").GetString());
        await admin.PostAsync($"{url}/{aId}/approve", null);
        await owner.PostAsync($"/api/v1/me/vehicles/{aId}/deactivate", null);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsync($"/api/v1/me/vehicles/{aId}", Form("car", "RTY522", card: false))).StatusCode);
    }
}
