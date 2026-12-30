using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Turnos de portería (E09 › CU-1.09.10).</summary>
[Collection(ApiCollection.Name)]
public class GateShiftEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Complex = $"/api/v1/complexes/{DevSeeder.DemoComplexId}";

    private HttpClient Client(JsonElement session)
    {
        var c = factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        return c;
    }

    private async Task<HttpClient> As(string email) =>
        Client(await Ok(await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password })));

    private static async Task<JsonElement> Ok(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(expected == res.StatusCode, $"{res.StatusCode}: {body}");
        return body.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(body);
    }

    /// <summary>Un vigilante nuevo por prueba: así no se cruzan los turnos.</summary>
    private async Task<(HttpClient Client, string Id, string Name)> Guard(HttpClient admin)
    {
        var tag = Guid.NewGuid().ToString("N")[..10];
        var name = $"Turno {tag}";
        var created = await Ok(await admin.PostAsJsonAsync($"{Complex}/users", new
        {
            role = "guard", name, document = $"CC {tag}", phone = "300 000 0000", email = $"{tag}@ejemplo.test", securityCompany = "Seguridad Ficticia Ltda.", dataAuthorized = true,
        }), HttpStatusCode.Created);
        var session = await Ok(await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/first-password", new
        {
            email = $"{tag}@ejemplo.test", password = created.GetProperty("temporaryPassword").GetString(), newPassword = "clave-propia-123",
        }));
        return (Client(session), created.GetProperty("user").GetProperty("id").GetString()!, name);
    }

    private static async Task<JsonElement> Status(HttpClient c, string device) => await Ok(await c.GetAsync($"/api/v1/gate/shift?device={device}"));

    private static async Task<string> Start(HttpClient c, string device) =>
        (await Ok(await c.PostAsJsonAsync("/api/v1/gate/shifts", new { device }))).GetProperty("id").GetString()!;

    private static async Task<JsonElement> Listed(HttpClient admin, string id) =>
        (await Ok(await admin.GetAsync($"{Complex}/gate-shifts?pageSize=100"))).GetProperty("items").EnumerateArray().Single(x => x.GetProperty("id").GetString() == id);

    private static bool IsNull(JsonElement e, string key) => e.GetProperty(key).ValueKind == JsonValueKind.Null;

    [Fact]
    public async Task Recibe_registra_y_cierra_su_turno()
    {
        var admin = await As("admin@ejemplo.test");
        var (guard, _, name) = await Guard(admin);
        var device = Guid.NewGuid().ToString();

        var before = await Status(guard, device);
        Assert.True(IsNull(before, "current") && IsNull(before, "previousGuard"));
        var summary = await Ok(await guard.GetAsync("/api/v1/gate/summary"));
        Assert.Equal(summary.GetProperty("visitorsInside").GetInt32(), before.GetProperty("handover").GetProperty("visitorsInside").GetInt32());
        Assert.Equal(summary.GetProperty("parcelsPending").GetInt32(), before.GetProperty("handover").GetProperty("parcelsPending").GetInt32());

        var id = await Start(guard, device);
        // Repetir, o ingresar otra vez en otro equipo, sigue en el mismo turno.
        Assert.Equal(id, await Start(guard, device));
        Assert.Equal(id, (await Status(guard, Guid.NewGuid().ToString())).GetProperty("current").GetProperty("id").GetString());
        var open = await Listed(admin, id);
        Assert.Equal(name, open.GetProperty("guard").GetString());
        Assert.True(IsNull(open, "closedAt"));

        // La bitácora del turno empieza en cero aunque el día ya tenga registros.
        Assert.Equal(0, (await Ok(await guard.GetAsync("/api/v1/gate/log?shift=true"))).GetArrayLength());
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/denials", new { name }));
        var log = await Ok(await guard.GetAsync("/api/v1/gate/log?shift=true"));
        Assert.Contains(name, Assert.Single(log.EnumerateArray()).GetProperty("who").GetString());

        for (var i = 0; i < 2; i++) await Ok(await guard.PostAsync($"/api/v1/gate/shifts/{id}/close", null), HttpStatusCode.NoContent);
        Assert.Equal("guard", (await Listed(admin, id)).GetProperty("closure").GetString());
        Assert.True(IsNull(await Status(guard, device), "current"));
    }

    [Fact]
    public async Task Solo_se_cierra_el_turno_abierto_en_el_mismo_equipo()
    {
        var admin = await As("admin@ejemplo.test");
        var (first, _, firstName) = await Guard(admin);
        var (second, _, _) = await Guard(admin);
        var (third, _, _) = await Guard(admin);
        var (gate, other) = (Guid.NewGuid().ToString(), Guid.NewGuid().ToString());
        var one = await Start(first, gate);

        // Dos vigilantes a la vez, cada uno en su equipo.
        var parallel = await Start(third, other);
        Assert.True(IsNull(await Listed(admin, one), "closedAt"));

        Assert.Equal(firstName, (await Status(second, gate)).GetProperty("previousGuard").GetString());
        await Start(second, gate);
        Assert.Equal("userChange", (await Listed(admin, one)).GetProperty("closure").GetString());
        Assert.True(IsNull(await Listed(admin, parallel), "closedAt"));
    }

    [Fact]
    public async Task Dos_toques_a_la_vez_abren_un_solo_turno()
    {
        var admin = await As("admin@ejemplo.test");
        var (guard, _, name) = await Guard(admin);
        var device = Guid.NewGuid().ToString();
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Start(guard, device)));
        var mine = (await Ok(await admin.GetAsync($"{Complex}/gate-shifts?pageSize=100"))).GetProperty("items").EnumerateArray().Where(x => x.GetProperty("guard").GetString() == name).ToList();
        Assert.Single(mine, x => IsNull(x, "closedAt"));
    }

    [Theory]
    [InlineData("reset-pin", "accessReset")]
    [InlineData("reset-password", "accessReset")]
    [InlineData("deactivate", "deactivated")]
    public async Task Restablecer_el_acceso_o_dar_de_baja_cierra_el_turno(string action, string closure)
    {
        var admin = await As("admin@ejemplo.test");
        var (guard, userId, _) = await Guard(admin);
        async Task<bool> OnDuty() => (await Ok(await admin.GetAsync($"{Complex}/users"))).EnumerateArray().Single(u => u.GetProperty("id").GetString() == userId).GetProperty("onDuty").GetBoolean();

        Assert.False(await OnDuty());
        var id = await Start(guard, Guid.NewGuid().ToString());
        Assert.True(await OnDuty());
        await Ok(await admin.PostAsync($"{Complex}/users/{userId}/{action}", null));
        Assert.Equal(closure, (await Listed(admin, id)).GetProperty("closure").GetString());
        Assert.False(await OnDuty());
    }

    [Fact]
    public async Task Un_turno_olvidado_se_ve_cerrado_y_no_se_recupera()
    {
        var admin = await As("admin@ejemplo.test");
        var (guard, _, _) = await Guard(admin);
        var device = Guid.NewGuid().ToString();
        var id = await Start(guard, device);
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<RexiDbContext>().GateShifts.Where(s => s.Id == Guid.Parse(id))
                .ExecuteUpdateAsync(u => u.SetProperty(s => s.OpenedAt, DateTimeOffset.UtcNow.AddHours(-30)));

        Assert.Equal("expired", (await Listed(admin, id)).GetProperty("closure").GetString());
        Assert.True(IsNull(await Status(guard, device), "current"));
        Assert.NotEqual(id, await Start(guard, device));
        Assert.Equal("expired", (await Listed(admin, id)).GetProperty("closure").GetString());
    }

    [Fact]
    public async Task Cada_rol_ve_lo_suyo()
    {
        var admin = await As("admin@ejemplo.test");
        var (guard, _, _) = await Guard(admin);
        var (other, _, _) = await Guard(admin);
        var id = await Start(guard, Guid.NewGuid().ToString());
        await Ok(await other.PostAsync($"/api/v1/gate/shifts/{id}/close", null), HttpStatusCode.NotFound);
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/shifts", new { }), HttpStatusCode.UnprocessableEntity);
        await Ok(await guard.GetAsync($"{Complex}/gate-shifts"), HttpStatusCode.Forbidden);
        await Ok(await (await As("propietario@ejemplo.test")).GetAsync("/api/v1/gate/shift"), HttpStatusCode.Forbidden);
        await Ok(await admin.GetAsync($"/api/v1/complexes/{Guid.NewGuid()}/gate-shifts"), HttpStatusCode.NotFound);
    }
}
