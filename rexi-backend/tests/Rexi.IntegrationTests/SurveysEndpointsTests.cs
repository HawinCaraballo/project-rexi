using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Surveys;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Encuestas (openspec/changes/encuestas-votaciones): crear, votar por unidad, resultados agregados, cerrar y cancelar.</summary>
[Collection(ApiCollection.Name)]
public class SurveysEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/surveys";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private async Task<Guid> Tower(string name)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        return (await db.Towers.FirstAsync(t => t.ComplexId == DevSeeder.DemoComplexId && t.Name == name)).Id;
    }

    private async Task Clean()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        await db.Surveys.Where(s => s.ComplexId == DevSeeder.DemoComplexId).ExecuteDeleteAsync();
    }

    private static object Body(string question = "¿Pintamos la fachada de azul o gris?", string[]? options = null, object? towerIds = null, int audience = 0, DateTimeOffset? closes = null) =>
        new { question, options = options ?? ["Azul", "Gris"], audience, towerIds, closesAt = (closes ?? DateTimeOffset.UtcNow.AddDays(7)).ToOffset(TimeSpan.FromHours(-5)) };

    private static async Task<JsonElement> Create(HttpClient admin, object body)
    {
        var res = await admin.PostAsJsonAsync(Base, body);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.NotNull(res.Headers.Location);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> Mine(HttpClient resident, string id) =>
        (await resident.GetFromJsonAsync<JsonElement>("/api/v1/me/surveys")).EnumerateArray().First(s => s.GetProperty("id").GetString() == id);

    private static string Option(JsonElement survey, int i) => survey.GetProperty("options")[i].GetProperty("id").GetString()!;

    [Fact]
    public async Task Solo_la_administradora_gestiona_las_encuestas()
    {
        foreach (var email in new[] { "propietario@ejemplo.test", "porteria@ejemplo.test" })
        {
            var c = await As(email);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(Base)).StatusCode);
        }
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/v1/me/surveys")).StatusCode);
    }

    [Fact]
    public async Task Crear_valida_opciones_y_fecha_de_cierre()
    {
        var admin = await As("admin@ejemplo.test");
        var one = await admin.PostAsJsonAsync(Base, Body(options: ["Azul"]));
        Assert.Equal((HttpStatusCode)422, one.StatusCode);
        Assert.Contains("options", await one.Content.ReadAsStringAsync());

        var past = await admin.PostAsJsonAsync(Base, Body(closes: DateTimeOffset.UtcNow.AddDays(-1)));
        Assert.Equal((HttpStatusCode)422, past.StatusCode);
        Assert.Contains("closesAt", await past.Content.ReadAsStringAsync());

        Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync(Base, Body(options: ["Azul", "azul"]))).StatusCode);
        Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync(Base, Body(question: " "))).StatusCode);
        Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync(Base, Body(audience: 1, towerIds: new[] { Guid.NewGuid() }))).StatusCode);
    }

    [Fact]
    public async Task La_unidad_vota_una_vez_cambia_su_voto_y_los_resultados_son_agregados()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        try
        {
            var s = await Create(admin, Body());
            var id = s.GetProperty("id").GetString()!;
            Assert.Equal("open", s.GetProperty("status").GetString());

            var azul = Option(s, 0);
            var gris = Option(s, 1);
            Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{id}/vote", new { optionId = azul })).StatusCode);
            // El arrendatario vive en la misma unidad: su voto reemplaza al del propietario.
            Assert.Equal(HttpStatusCode.NoContent, (await tenant.PutAsJsonAsync($"/api/v1/me/surveys/{id}/vote", new { optionId = gris })).StatusCode);

            var mine = await Mine(owner, id);
            Assert.Equal(gris, mine.GetProperty("units")[0].GetProperty("votedOptionId").GetString());
            // Abierta: el residente no ve conteos.
            Assert.Equal(JsonValueKind.Null, mine.GetProperty("options")[0].GetProperty("votes").ValueKind);

            var detail = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}");
            Assert.Equal(1, detail.GetProperty("votes").GetInt32());
            Assert.Equal(0, detail.GetProperty("options")[0].GetProperty("votes").GetInt32());
            Assert.Equal(1, detail.GetProperty("options")[1].GetProperty("votes").GetInt32());
            Assert.Equal(100, detail.GetProperty("options")[1].GetProperty("percent").GetInt32());

            // Privacidad: nada de unidades ni personas en lo que ve la administradora.
            var text = detail.GetRawText();
            foreach (var personal in new[] { "A-103", "unitId", "Alejandro", "Laura", "userId" }) Assert.DoesNotContain(personal, text, StringComparison.OrdinalIgnoreCase);

            // Al cerrar, todos ven el conteo y la participación.
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/{id}/close", null)).StatusCode);
            var closed = await Mine(owner, id);
            Assert.Equal("closed", closed.GetProperty("status").GetString());
            Assert.Equal(1, closed.GetProperty("options")[1].GetProperty("votes").GetInt32());
            Assert.True(closed.GetProperty("participation").GetInt32() >= 0);
            Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{id}/vote", new { optionId = azul })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{id}/close", null)).StatusCode);
        }
        finally { await Clean(); }
    }

    [Fact]
    public async Task Fuera_de_la_audiencia_responde_403_y_la_opcion_ajena_se_rechaza()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        try
        {
            // La unidad A-103 está en la Torre A: una encuesta solo de la Torre B no es para ella.
            var s = await Create(admin, Body(audience: 1, towerIds: new[] { await Tower("Torre B") }));
            var id = s.GetProperty("id").GetString()!;
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{id}/vote", new { optionId = Option(s, 0) })).StatusCode);
            Assert.DoesNotContain(id, (await owner.GetStringAsync("/api/v1/me/surveys")));

            var inA = await Create(admin, Body(audience: 1, towerIds: new[] { await Tower("Torre A") }));
            var aid = inA.GetProperty("id").GetString()!;
            Assert.Equal((HttpStatusCode)422, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{aid}/vote", new { optionId = Option(s, 0) })).StatusCode);
            Assert.Equal((HttpStatusCode)422, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{aid}/vote", new { })).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{aid}/vote", new { optionId = Option(inA, 0) })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{Guid.NewGuid()}/vote", new { optionId = Option(inA, 0) })).StatusCode);
        }
        finally { await Clean(); }
    }

    [Fact]
    public async Task Cancelar_deja_el_motivo_sin_resultados()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        try
        {
            var s = await Create(admin, Body());
            var id = s.GetProperty("id").GetString()!;
            Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/{id}/cancel", new { reason = " " })).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{Base}/{id}/cancel", new { reason = "Se resolvió en el consejo" })).StatusCode);

            var mine = await Mine(owner, id);
            Assert.Equal("cancelled", mine.GetProperty("status").GetString());
            Assert.Equal("Se resolvió en el consejo", mine.GetProperty("cancelReason").GetString());
            Assert.False(mine.GetProperty("canVote").GetBoolean());
            Assert.Equal(JsonValueKind.Null, mine.GetProperty("options")[0].GetProperty("votes").ValueKind);
            Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{id}/vote", new { optionId = Option(s, 0) })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Base}/{id}/cancel", new { reason = "Otra vez" })).StatusCode);
        }
        finally { await Clean(); }
    }

    [Fact]
    public async Task El_cierre_automatico_cierra_al_vencer_y_el_voto_en_la_ventana_responde_409()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        try
        {
            var s = await Create(admin, Body());
            var id = Guid.Parse(s.GetProperty("id").GetString()!);
            using (var scope = factory.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Database
                    .ExecuteSqlInterpolatedAsync($"UPDATE surveys.surveys SET closes_at = now() - interval '1 minute' WHERE id = {id}");

            // Venció pero el trabajador aún no la cierra: el voto no entra.
            Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync($"/api/v1/me/surveys/{id}/vote", new { optionId = Option(s, 0) })).StatusCode);

            using (var scope = factory.Services.CreateScope())
                Assert.True(await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CloseDueSurveysCommand()) >= 1);
            Assert.Equal("closed", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}")).GetProperty("status").GetString());
        }
        finally { await Clean(); }
    }
}
