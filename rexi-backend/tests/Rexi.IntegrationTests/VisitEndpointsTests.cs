using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class VisitEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static string Tomorrow() => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).AddDays(1).ToString("yyyy-MM-dd");

    [Fact]
    public async Task El_residente_registra_cancela_y_extiende_visitas()
    {
        var owner = await As("propietario@ejemplo.test");

        // CU-1.04.01: validaciones con los textos del prototipo.
        var vacia = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "oneTime", visitorName = "", date = Tomorrow(), durationHours = 4 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, vacia.StatusCode);
        var texto = await vacia.Content.ReadAsStringAsync();
        Assert.Contains("Escribe el nombre del visitante", texto);
        Assert.Contains("Elige la hora de llegada", texto);

        var rules = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/visits/rules");
        Assert.Equal(24, rules.GetProperty("maxHours").GetInt32());
        Assert.Equal(6, rules.GetProperty("parkingTotal").GetInt32());

        // Puntual para mañana: aún no vigente, con código de 6 sin O, 0, I ni 1.
        var res = await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "oneTime", visitorName = "Rosa Elena Galván", plate = "fgh 321", date = Tomorrow(), time = "09:00", durationHours = 4 });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var visita = await res.Content.ReadFromJsonAsync<JsonElement>();
        var id = visita.GetProperty("id").GetString();
        var code = visita.GetProperty("shortCode").GetString()!;
        Assert.Matches("^[A-HJ-NP-Z2-9]{6}$", code);
        Assert.Equal("FGH321", visita.GetProperty("plate").GetString());
        Assert.Equal("notYetValid", visita.GetProperty("status").GetString());
        Assert.Equal("upcoming", visita.GetProperty("group").GetString());
        Assert.Equal(4, (visita.GetProperty("endsAt").GetDateTimeOffset() - visita.GetProperty("startsAt").GetDateTimeOffset()).TotalHours);

        // CU-1.04.02: frecuente de lunes a viernes; la lista la filtra por grupo.
        var freq = await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "frequent", visitorName = "Edilsa María Causil", days = new[] { 1, 2, 3, 4, 5 }, from = "07:00", to = "17:00" });
        Assert.Equal(HttpStatusCode.OK, freq.StatusCode);
        var frecuentes = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/visits?group=frequent");
        Assert.Contains(frecuentes.EnumerateArray(), v => v.GetProperty("visitorName").GetString() == "Edilsa María Causil");
        var mal = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "frequent", visitorName = "X", days = Array.Empty<int>(), from = "07:00", to = "07:00" });
        var malTexto = await mal.Content.ReadAsStringAsync();
        Assert.Contains("Elige al menos un día", malTexto);
        Assert.Contains("Debe ser distinta de la hora de inicio", malTexto);

        // CU-1.04.06: extender no pasa de 24 horas desde el inicio.
        var inicio = visita.GetProperty("startsAt").GetDateTimeOffset();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await owner.PostAsJsonAsync($"/api/v1/me/visits/{id}/extend", new { endsAt = inicio.AddHours(25) })).StatusCode);
        var ext = await (await owner.PostAsJsonAsync($"/api/v1/me/visits/{id}/extend", new { endsAt = inicio.AddHours(8) })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(inicio.AddHours(8), ext.GetProperty("endsAt").GetDateTimeOffset());

        // CU-1.04.05: cancelar la deja en «Vencidos» como cancelada.
        var cancel = await (await owner.PostAsync($"/api/v1/me/visits/{id}/cancel", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("cancelled", cancel.GetProperty("status").GetString());
        Assert.Equal("expired", cancel.GetProperty("group").GetString());

        // La lista es de la unidad: la arrendataria de A-103 también la ve.
        var tenant = await As("arrendatario@ejemplo.test");
        Assert.Equal(HttpStatusCode.OK, (await tenant.GetAsync($"/api/v1/me/visits/{id}")).StatusCode);
        // Un enlace viejo o un id que no existe: «Esta visita ya no existe».
        var ajena = await owner.GetAsync($"/api/v1/me/visits/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, ajena.StatusCode);
        Assert.Contains("Esta visita ya no existe", await ajena.Content.ReadAsStringAsync());
    }
}
