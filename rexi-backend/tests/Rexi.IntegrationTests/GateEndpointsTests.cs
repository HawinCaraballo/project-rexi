using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class GateEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    [Fact]
    public async Task Porteria_busca_registra_entrada_y_salida_y_deja_la_bitacora()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/v1/gate/search?q=A103")).StatusCode);

        // Una visita vigente desde ahora, con vehículo.
        var ahora = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));
        var visita = await (await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "oneTime", visitorName = "Camila Ortiz", plate = "GTE482", date = ahora.ToString("yyyy-MM-dd"), time = ahora.ToString("HH:mm"), durationHours = 4 }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var id = visita.GetProperty("id").GetString();

        // Por placa y por código: autorizada, con la unidad sin cortar.
        var porPlaca = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/search?q=gte 482");
        Assert.Equal("match", porPlaca.GetProperty("kind").GetString());
        var r = porPlaca.GetProperty("matches")[0];
        Assert.Equal("authorized", r.GetProperty("outcome").GetString());
        Assert.StartsWith("Camila Ortiz | Visita a A‑103 | GTE482 | Hasta las ", r.GetProperty("detail").GetString());
        Assert.True(r.GetProperty("canEnter").GetBoolean());
        var porCodigo = await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/search?q={visita.GetProperty("shortCode").GetString()}");
        Assert.Equal(id, porCodigo.GetProperty("matches")[0].GetProperty("id").GetString());

        // Entrada, deshacer y otra vez entrada; luego salida.
        var entrada = await (await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "visit", id })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Camila Ortiz | QR", entrada.GetProperty("who").GetString());
        Assert.StartsWith("Visita hasta las ", entrada.GetProperty("note").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "visit", id })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await guard.PostAsync($"/api/v1/gate/events/{entrada.GetProperty("id").GetString()}/undo", null)).StatusCode);
        Assert.False((await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/visits/{id}")).GetProperty("inside").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "visit", id })).StatusCode);
        var adentro = await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/visits/{id}");
        Assert.True(adentro.GetProperty("inside").GetBoolean());
        Assert.StartsWith("Ya registró entrada a las ", adentro.GetProperty("note").GetString());
        var resumen = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/summary");
        Assert.True(resumen.GetProperty("parkingUsed").GetInt32() >= 1);
        Assert.Equal(HttpStatusCode.OK, (await guard.PostAsJsonAsync("/api/v1/gate/exits", new { type = "visit", id })).StatusCode);

        // «¿Quisiste decir…?» y búsqueda por unidad con sus residentes.
        var nada = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/search?q=GTE483");
        Assert.Equal("none", nada.GetProperty("kind").GetString());
        Assert.Contains("GTE482", nada.GetProperty("suggestions").EnumerateArray().Select(s => s.GetString()));
        var unidad = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/search?q=A-103");
        Assert.Equal("unit", unidad.GetProperty("kind").GetString());
        var unitId = unidad.GetProperty("unitId").GetString();
        var llamar = await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/units/{unitId}");
        Assert.Contains(llamar.GetProperty("residents").EnumerateArray(), x => x.GetProperty("name").GetString() == "Alejandro Sierra Banda" && x.GetProperty("role").GetString() == "Propietario");

        // Registro rápido por llamada y entrada negada.
        var vacio = await guard.PostAsJsonAsync("/api/v1/gate/quick-visits", new { unitId, visitorName = "", durationHours = 4 });
        Assert.Contains("Escribe el nombre del visitante", await vacio.Content.ReadAsStringAsync());
        var rapido = await (await guard.PostAsJsonAsync("/api/v1/gate/quick-visits", new { unitId, visitorName = "Luis Vargas", durationHours = 2 })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Luis Vargas | Llamada", rapido.GetProperty("who").GetString());
        Assert.Equal("Autorizada por llamada", rapido.GetProperty("note").GetString());
        await guard.PostAsJsonAsync("/api/v1/gate/denials", new { unitId, note = "La unidad no autorizó o no contestó" });

        // B2: Luis está adentro; corregir su entrada («no pasó») lo saca y libera el cupo, sin borrar el registro.
        var dentro = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/inside");
        Assert.Contains(dentro.EnumerateArray(), x => x.GetProperty("name").GetString() == "Luis Vargas");
        var sinMotivo = await guard.PostAsJsonAsync("/api/v1/gate/corrections", new { eventId = rapido.GetProperty("id").GetString(), kind = "void", reason = "" });
        Assert.Contains("Cuenta qué pasó", await sinMotivo.Content.ReadAsStringAsync());
        var correccion = await (await guard.PostAsJsonAsync("/api/v1/gate/corrections",
            new { eventId = rapido.GetProperty("id").GetString(), kind = "void", reason = "Se registró en la unidad equivocada" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("correction", correccion.GetProperty("kind").GetString());
        Assert.Equal("Entrada de Luis Vargas anulada. Motivo: Se registró en la unidad equivocada", correccion.GetProperty("note").GetString());
        Assert.DoesNotContain((await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/inside")).EnumerateArray(), x => x.GetProperty("name").GetString() == "Luis Vargas");
        Assert.Equal(HttpStatusCode.Conflict, (await guard.PostAsync($"/api/v1/gate/events/{correccion.GetProperty("id").GetString()}/undo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await guard.PostAsJsonAsync("/api/v1/gate/corrections",
            new { eventId = rapido.GetProperty("id").GetString(), kind = "void", reason = "Otra vez lo mismo" })).StatusCode);

        var bitacora = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/log");
        var tipos = bitacora.EnumerateArray().Select(e => (e.GetProperty("kind").GetString(), e.GetProperty("who").GetString())).ToList();
        Assert.Contains(("denied", "Visitante sin registro"), tipos);
        Assert.Contains(("exit", "Camila Ortiz | QR"), tipos);
        // Lo deshecho no aparece: una sola entrada de Camila.
        Assert.Single(tipos, t => t == ("entry", "Camila Ortiz | QR"));
        // La entrada anulada sigue en la bitácora, marcada.
        Assert.Contains(bitacora.EnumerateArray(), e => e.GetProperty("who").GetString() == "Luis Vargas | Llamada" && e.GetProperty("voided").GetBoolean());
    }

    [Fact]
    public async Task Se_avisa_una_vez_cuando_la_visita_vence_adentro()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var ahora = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));
        var visita = await (await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "oneTime", visitorName = "Rosa Pineda", date = ahora.ToString("yyyy-MM-dd"), time = ahora.ToString("HH:mm"), durationHours = 1 }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var id = Guid.Parse(visita.GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "visit", id })).StatusCode);

        async Task<DateTimeOffset?> Avisada()
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            return (await db.Visits.AsNoTracking().FirstAsync(v => v.Id == id)).OverdueNotifiedAt;
        }
        async Task Revisar()
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new NotifyOverdueVisitsCommand());
        }

        // Vigente: no se avisa.
        await Revisar();
        Assert.Null(await Avisada());

        // Vence adentro: un solo aviso.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var v = await db.Visits.FirstAsync(x => x.Id == id);
            v.EndsAt = DateTimeOffset.UtcNow.AddMinutes(-5);
            await db.SaveChangesAsync();
        }
        await Revisar();
        var primera = await Avisada();
        Assert.NotNull(primera);
        await Revisar();
        Assert.Equal(primera, await Avisada());

        // El residente la ve como vencida que sigue adentro; al extender, el aviso se puede repetir.
        var vista = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/visits/{id}");
        Assert.Equal("inside", vista.GetProperty("group").GetString());
        Assert.Equal("expired", vista.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/v1/me/visits/{id}/extend", new { endsAt = DateTimeOffset.UtcNow.AddHours(1) })).StatusCode);
        Assert.Null(await Avisada());
        Assert.Equal(HttpStatusCode.OK, (await guard.PostAsJsonAsync("/api/v1/gate/exits", new { type = "visit", id })).StatusCode);
    }

    [Fact]
    public async Task Porteria_encuentra_al_residente_y_su_familia_por_documento()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var home = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/home");
        var unitId = home.GetProperty("unitId").GetString();
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/v1/me/home/{unitId}/family", new { name = "Tomás Familiar Portería", document = "TI 1.122.334.455", authorized = true })).StatusCode);

        var propietario = await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/search?q=99000 00103");
        // Otras pruebas le agregan unidades: con varias, el vigilante elige.
        var m = propietario.GetProperty("matches").EnumerateArray().Single(x => x.GetProperty("unit").GetString() == "A-103");
        Assert.Equal("resident", m.GetProperty("type").GetString());
        Assert.Equal("authorized", m.GetProperty("outcome").GetString());
        Assert.Equal("Propietario | Alejandro Sierra Banda | Unidad A\u2011103", m.GetProperty("detail").GetString());
        Assert.True(m.GetProperty("canEnter").GetBoolean());

        var familia = (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/search?q=1122334455")).GetProperty("matches")[0];
        Assert.Equal("Núcleo familiar | Tomás Familiar Portería | Unidad A\u2011103", familia.GetProperty("detail").GetString());
        var entrada = await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "resident", id = familia.GetProperty("id").GetString() });
        Assert.Equal(HttpStatusCode.OK, entrada.StatusCode);
        Assert.Equal("resident", (await entrada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("kind").GetString());

        // «Dice ser residente».
        var vacio = await guard.PostAsJsonAsync("/api/v1/gate/verify-resident", new { document = "9900" });
        var e = (await vacio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Elige la unidad", e.GetProperty("unitId")[0].GetString());
        Assert.Equal("Escribe el documento completo, solo números", e.GetProperty("document")[0].GetString());
        var si = await (await guard.PostAsJsonAsync("/api/v1/gate/verify-resident", new { unitId, document = "9900000103" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(si.GetProperty("found").GetBoolean());
        Assert.Equal("Alejandro Sierra Banda", si.GetProperty("match").GetProperty("name").GetString());
        var no = await (await guard.PostAsJsonAsync("/api/v1/gate/verify-resident", new { unitId, document = "1234567890" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(no.GetProperty("found").GetBoolean());
    }
}
