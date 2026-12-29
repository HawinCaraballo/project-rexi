using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Usuarios del conjunto (E09 › CU-1.09.07 a .09): cuentas de administración y portería, datos temporales y PIN.</summary>
[Collection(ApiCollection.Name)]
public class StaffEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/users";
    private const string Own = "clave-propia-123";

    private HttpClient Client() => factory.CreateClient(new() { HandleCookies = false });

    private static HttpClient With(HttpClient c, JsonElement session)
    {
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        return c;
    }

    private async Task<HttpClient> As(string email, string password = RexiApiFactory.Password)
    {
        var c = Client();
        return With(c, await Ok(await Post(c, "auth/login", new { email, password })));
    }

    private static Task<HttpResponseMessage> Post(HttpClient c, string path, object? body = null) =>
        c.PostAsJsonAsync(path.StartsWith('/') ? path : $"/api/v1/{path}", body ?? new { });

    private static async Task<JsonElement> Ok(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.True(expected == res.StatusCode, $"{res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static int _n;

    private static object NewUser(string role, string? email = null, string name = "Rosa Prueba Lora", string? document = null) => new
    {
        role, name, email = email ?? $"equipo{Interlocked.Increment(ref _n)}-{Guid.NewGuid():N}@ejemplo.test",
        document = document ?? $"CC {Guid.NewGuid():N}"[..20], phone = "300 000 0000",
        securityCompany = role == "guard" ? "Seguridad Ficticia Ltda." : null, dataAuthorized = true,
    };

    private static string S(JsonElement e, params string[] path) => path.Aggregate(e, (x, p) => x.GetProperty(p)).GetString()!;

    [Fact]
    public async Task Solo_la_administracion_del_conjunto_maneja_los_usuarios()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client().GetAsync(Base)).StatusCode);
        foreach (var email in new[] { "propietario@ejemplo.test", "porteria@ejemplo.test" })
        {
            var c = await As(email);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(Base)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Post(c, Base, NewUser("admin"))).StatusCode);
        }
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/v1/complexes/{Guid.NewGuid()}/users")).StatusCode);
        var list = await admin.GetFromJsonAsync<JsonElement>(Base);
        Assert.Contains(list.EnumerateArray(), u => S(u, "email") == "admin@ejemplo.test" && u.GetProperty("isMe").GetBoolean());
        Assert.Contains(list.EnumerateArray(), u => S(u, "email") == "porteria@ejemplo.test" && S(u, "role") == "guard");
    }

    [Fact]
    public async Task Una_administradora_nueva_cambia_su_clave_e_ingresa_al_conjunto()
    {
        var admin = await As("admin@ejemplo.test");
        var res = await Post(admin, Base, NewUser("admin"));
        Assert.True(res.Headers.CacheControl!.NoStore);
        var created = await Ok(res, HttpStatusCode.Created);
        var (email, temp) = (S(created, "user", "email"), S(created, "temporaryPassword"));
        Assert.Equal("pending", S(created, "user", "state"));
        Assert.Equal(JsonValueKind.Null, created.GetProperty("temporaryPin").ValueKind);

        // La temporal no abre sesión: pide crear la propia.
        var c = Client();
        var login = await Ok(await Post(c, "auth/login", new { email, password = temp }), HttpStatusCode.Forbidden);
        Assert.Equal("clave-temporal", S(login, "code"));
        await Ok(await Post(c, "auth/first-password", new { email, password = "otra", newPassword = Own }), HttpStatusCode.Unauthorized);
        await Ok(await Post(c, "auth/first-password", new { email, password = temp, newPassword = temp }), HttpStatusCode.UnprocessableEntity);
        var session = await Ok(await Post(c, "auth/first-password", new { email, password = temp, newPassword = Own }));
        Assert.Equal("Admin", S(session, "user", "role"));

        // Ya no sirve la temporal, y first-password no sirve para cambiar una clave propia.
        await Ok(await Post(Client(), "auth/login", new { email, password = temp }), HttpStatusCode.Unauthorized);
        await Ok(await Post(Client(), "auth/first-password", new { email, password = Own, newPassword = "otra-clave-123" }), HttpStatusCode.Unauthorized);

        var list = await With(c, session).GetFromJsonAsync<JsonElement>(Base);
        Assert.Equal("active", S(list.EnumerateArray().Single(u => S(u, "email") == email), "state"));
    }

    [Fact]
    public async Task Porteria_ingresa_con_correo_o_con_pin()
    {
        var admin = await As("admin@ejemplo.test");
        var name = $"Zoila Q{Guid.NewGuid():N}"[..20];
        var one = await Ok(await Post(admin, Base, NewUser("guard", name: name)), HttpStatusCode.Created);
        var two = await Ok(await Post(admin, Base, NewUser("guard", name: name)), HttpStatusCode.Created);
        var (username, pin) = (S(one, "user", "username"), S(one, "temporaryPin"));
        Assert.Equal(username + "2", S(two, "user", "username"));

        var c = Client();
        Assert.Equal("pin-temporal", S(await Ok(await Post(c, "auth/pin", new { username, pin }), HttpStatusCode.Forbidden), "code"));
        await Ok(await Post(c, "auth/first-pin", new { username, pin, newPin = "123456" }), HttpStatusCode.UnprocessableEntity);
        await Ok(await Post(c, "auth/first-pin", new { username, pin, newPin = pin == "730416" ? "730418" : "730416" }));
        var session = await Ok(await Post(c, "auth/pin", new { username = username.ToUpperInvariant(), pin = pin == "730416" ? "730418" : "730416" }));
        Assert.Equal("Guard", S(session, "user", "role"));
        Assert.Equal(HttpStatusCode.OK, (await With(c, session).GetAsync("/api/v1/gate/summary")).StatusCode);

        // La misma persona, con su correo.
        var byEmail = await Ok(await Post(Client(), "auth/first-password", new { email = S(one, "user", "email"), password = S(one, "temporaryPassword"), newPassword = Own }));
        Assert.Equal(S(session, "user", "id"), S(byEmail, "user", "id"));
    }

    [Fact]
    public async Task Cinco_pines_equivocados_bloquean_y_restablecer_desbloquea()
    {
        var admin = await As("admin@ejemplo.test");
        var guard = await Ok(await Post(admin, Base, NewUser("guard")), HttpStatusCode.Created);
        var (id, username, pin) = (S(guard, "user", "id"), S(guard, "user", "username"), S(guard, "temporaryPin"));
        var wrong = pin == "000000" ? "000001" : "000000";
        var c = Client();
        var unknown = await Ok(await Post(c, "auth/pin", new { username = "nadie-con-este-usuario", pin }), HttpStatusCode.Unauthorized);
        var first = await Ok(await Post(c, "auth/pin", new { username, pin = wrong }), HttpStatusCode.Unauthorized);
        Assert.Equal(S(unknown, "title"), S(first, "title"));
        for (var i = 0; i < 4; i++) await Post(c, "auth/pin", new { username, pin = wrong });
        Assert.Contains("16 minutos", S(await Ok(await Post(c, "auth/pin", new { username, pin }), HttpStatusCode.Unauthorized), "title"));
        Assert.Equal("locked", S((await admin.GetFromJsonAsync<JsonElement>(Base)).EnumerateArray().Single(u => S(u, "id") == id), "state"));

        var reset = await Ok(await Post(admin, $"{Base}/{id}/reset-pin"));
        Assert.Equal(username, S(reset, "user", "username"));
        await Ok(await Post(c, "auth/pin", new { username, pin = S(reset, "temporaryPin") }), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Dar_de_baja_cierra_la_sesion_y_reactivar_devuelve_el_acceso()
    {
        var admin = await As("admin@ejemplo.test");
        foreach (var role in new[] { "admin", "guard" })
        {
            var created = await Ok(await Post(admin, Base, NewUser(role)), HttpStatusCode.Created);
            var (id, email) = (S(created, "user", "id"), S(created, "user", "email"));
            var first = await Post(Client(), "auth/first-password", new { email, password = S(created, "temporaryPassword"), newPassword = Own });
            var token = With(Client(), await Ok(first));
            var cookie = first.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

            Assert.Equal("deactivated", S(await Ok(await Post(admin, $"{Base}/{id}/deactivate")), "state"));
            await Ok(await Post(Client(), "auth/login", new { email, password = Own }), HttpStatusCode.Unauthorized);
            var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
            refresh.Headers.Add("Cookie", cookie);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Client().SendAsync(refresh)).StatusCode);
            if (role == "admin") Assert.Equal(HttpStatusCode.NotFound, (await token.GetAsync(Base)).StatusCode);
            await Ok(await Post(admin, $"{Base}/{id}/reset-password"), HttpStatusCode.Conflict);

            Assert.Equal("active", S(await Ok(await Post(admin, $"{Base}/{id}/activate")), "state"));
            await Ok(await Post(Client(), "auth/login", new { email, password = Own }));
        }
    }

    [Fact]
    public async Task Nadie_se_da_de_baja_a_si_mismo()
    {
        var admin = await As("admin@ejemplo.test");
        var me = S((await admin.GetFromJsonAsync<JsonElement>(Base)).EnumerateArray().Single(u => u.GetProperty("isMe").GetBoolean()), "id");
        await Ok(await Post(admin, $"{Base}/{me}/deactivate"), HttpStatusCode.Conflict);
        await Ok(await Post(admin, $"{Base}/{me}/reset-password"), HttpStatusCode.Conflict);
        await Ok(await Post(admin, $"{Base}/{me}/reset-pin"), HttpStatusCode.Conflict);
        await Ok(await Post(admin, $"{Base}/{Guid.NewGuid()}/deactivate"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_correo_o_documento_repetido_se_rechaza()
    {
        var admin = await As("admin@ejemplo.test");
        async Task<JsonElement> Invalid(object body) => (await Ok(await Post(admin, Base, body), HttpStatusCode.UnprocessableEntity)).GetProperty("errors");

        Assert.Contains("Ya es usuario", (await Invalid(NewUser("admin", "admin@ejemplo.test"))).GetProperty("email")[0].GetString());
        Assert.Contains("ya tiene una cuenta", (await Invalid(NewUser("guard", "propietario@ejemplo.test"))).GetProperty("email")[0].GetString());
        var document = $"CC {Guid.NewGuid():N}"[..20];
        await Ok(await Post(admin, Base, NewUser("guard", document: document)), HttpStatusCode.Created);
        Assert.Contains("Ya es usuario", (await Invalid(NewUser("guard", document: document.ToLowerInvariant()))).GetProperty("document")[0].GetString());

        var empty = await Invalid(new { role = "guard", name = "Ana" });
        foreach (var field in new[] { "name", "document", "phone", "email", "securityCompany", "dataAuthorized" }) Assert.True(empty.TryGetProperty(field, out _), field);
        Assert.True((await Invalid(new { name = "Ana Bula" })).TryGetProperty("role", out _));
    }

    /// <summary>Quien administra dos conjuntos: se suma con su misma cuenta, y desde uno no se le toca el acceso al otro.</summary>
    [Fact]
    public async Task Una_cuenta_compartida_no_se_puede_tomar_desde_otro_conjunto()
    {
        var other = new Complex { Name = "Conjunto de prueba compartido", City = "Montería", Address = "Calle 1", Nit = "900000001-1" };
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            db.Complexes.Add(other);
            await db.SaveChangesAsync();
        }
        try
        {
            var platform = await As("plataforma@ejemplo.test");
            var created = await Ok(await Post(platform, $"/api/v1/complexes/{other.Id}/users", NewUser("admin")), HttpStatusCode.Created);
            var (id, email) = (S(created, "user", "id"), S(created, "user", "email"));
            // Es la única administradora de ese conjunto.
            await Ok(await Post(platform, $"/api/v1/complexes/{other.Id}/users/{id}/deactivate"), HttpStatusCode.Conflict);
            await Ok(await Post(Client(), "auth/first-password", new { email, password = S(created, "temporaryPassword"), newPassword = Own }));

            var admin = await As("admin@ejemplo.test");
            var linked = await Ok(await Post(admin, Base, NewUser("admin", email)), HttpStatusCode.Created);
            Assert.Equal(id, S(linked, "user", "id"));
            Assert.Equal(JsonValueKind.Null, linked.GetProperty("temporaryPassword").ValueKind);
            await Ok(await Post(admin, $"{Base}/{id}/reset-password"), HttpStatusCode.Conflict);

            // Dada de baja en este conjunto, sigue en el suyo.
            await Ok(await Post(admin, $"{Base}/{id}/deactivate"));
            var c = await As(email, Own);
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync(Base)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/v1/complexes/{other.Id}/users")).StatusCode);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Complexes.Where(x => x.Id == other.Id).ExecuteDeleteAsync();
        }
    }
}
