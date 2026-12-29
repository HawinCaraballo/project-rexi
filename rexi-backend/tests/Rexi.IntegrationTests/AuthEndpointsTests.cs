using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthEndpointsTests(RexiApiFactory factory)
{
    private const string Admin = "admin@ejemplo.test";

    private HttpClient Client() => factory.CreateClient(new() { HandleCookies = true });

    private static Task<HttpResponseMessage> Login(HttpClient c, string email, string password) =>
        c.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    [Fact]
    public async Task Ingresar_devuelve_token_y_deja_la_cookie_httpOnly()
    {
        var res = await Login(Client(), Admin, RexiApiFactory.Password);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.Equal("Admin", body.GetProperty("user").GetProperty("role").GetString());
        // La cabecera muestra el conjunto del perfil.
        Assert.Equal("Conjunto Residencial Mirador del Sinú", body.GetProperty("user").GetProperty("complexName").GetString());
        Assert.False(body.TryGetProperty("refreshToken", out _));
        var cookie = Assert.Single(res.Headers.GetValues("Set-Cookie"));
        Assert.Contains("rexi_refresh=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Contrasena_equivocada_da_401()
    {
        var res = await Login(Client(), "propietario@ejemplo.test", "equivocada");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Campos_invalidos_dan_422_con_errores_por_campo()
    {
        var res = await Login(Client(), "no-es-correo", "");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("email", out _));
    }

    [Fact]
    public async Task Me_pide_sesion()
    {
        var c = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/auth/me")).StatusCode);

        var login = await (await Login(c, "porteria@ejemplo.test", RexiApiFactory.Password)).Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());
        var me = await c.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");
        Assert.Equal("Guard", me.GetProperty("role").GetString());
        Assert.Equal("Conjunto Residencial Mirador del Sinú", me.GetProperty("complexName").GetString());

        // Plataforma no tiene conjunto.
        var plataforma = await (await Login(Client(), "plataforma@ejemplo.test", RexiApiFactory.Password)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, plataforma.GetProperty("user").GetProperty("complexName").ValueKind);
    }

    [Fact]
    public async Task Renovar_rota_el_token_y_reusar_el_viejo_cierra_todo()
    {
        var res = await Login(Client(), "arrendatario@ejemplo.test", RexiApiFactory.Password);
        var original = CookieValue(res);

        var refreshed = await Refresh(original);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var sesion = await refreshed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Conjunto Residencial Mirador del Sinú", sesion.GetProperty("user").GetProperty("complexName").GetString());
        var rotated = CookieValue(refreshed);
        Assert.NotEqual(original, rotated);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(original)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(rotated)).StatusCode);
    }

    [Fact]
    public async Task Salir_revoca_el_token()
    {
        var token = CookieValue(await Login(Client(), "propietario@ejemplo.test", RexiApiFactory.Password));
        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Cookie", $"rexi_refresh={token}");
        Assert.Equal(HttpStatusCode.NoContent, (await factory.CreateClient().SendAsync(logout)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Refresh(token)).StatusCode);
    }

    [Fact]
    public async Task Recuperar_no_revela_si_el_correo_existe()
    {
        var c = Client();
        var existe = await c.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = Admin });
        var noExiste = await c.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "nadie@ejemplo.test" });
        Assert.Equal(HttpStatusCode.OK, existe.StatusCode);
        Assert.Equal(await existe.Content.ReadAsStringAsync(), await noExiste.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Cinco_intentos_fallidos_bloquean_la_cuenta()
    {
        var c = Client();
        for (var i = 0; i < 5; i++) await Login(c, "plataforma@ejemplo.test", "equivocada");
        var res = await Login(c, "plataforma@ejemplo.test", RexiApiFactory.Password);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("15 minutos", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Editar_mis_datos_cambia_nombre_y_correo_y_actualiza_la_ficha()
    {
        const string original = "propietario@ejemplo.test", nuevo = "propietario.nuevo@ejemplo.test";
        var c = await Con(original);
        var antes = await c.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");
        var nombre = antes.GetProperty("fullName").GetString()!;
        try
        {
            // Solo el nombre: no pide contraseña.
            var res = await c.PutAsJsonAsync("/api/v1/auth/me", new { fullName = "  Nombre Editado ", email = original });
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.Equal("Nombre Editado", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("fullName").GetString());

            // El correo pide la contraseña actual, y no puede ser el de otra cuenta.
            await CampoConError(c, new { fullName = nombre, email = nuevo }, "currentPassword");
            await CampoConError(c, new { fullName = nombre, email = nuevo, currentPassword = "equivocada" }, "currentPassword");
            await CampoConError(c, new { fullName = nombre, email = Admin, currentPassword = RexiApiFactory.Password }, "email");
            await CampoConError(c, new { fullName = " ", email = original }, "fullName");

            res = await c.PutAsJsonAsync("/api/v1/auth/me", new { fullName = "Nombre Editado", email = nuevo, currentPassword = RexiApiFactory.Password });
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Login(Client(), nuevo, RexiApiFactory.Password)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(Client(), original, RexiApiFactory.Password)).StatusCode);

            // La ficha del directorio queda con los mismos datos.
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var id = antes.GetProperty("id").GetGuid();
            var fichas = await db.Residents.Where(r => r.UserId == id && r.Account == ResidentAccount.Active).ToListAsync();
            Assert.NotEmpty(fichas);
            Assert.All(fichas, f => { Assert.Equal("Nombre Editado", f.FullName); Assert.Equal(nuevo, f.Email); });
        }
        finally
        {
            await c.PutAsJsonAsync("/api/v1/auth/me", new { fullName = nombre, email = original, currentPassword = RexiApiFactory.Password });
        }
        Assert.Equal(HttpStatusCode.OK, (await Login(Client(), original, RexiApiFactory.Password)).StatusCode);
    }

    [Fact]
    public async Task Editar_mis_datos_pide_sesion() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client().PutAsJsonAsync("/api/v1/auth/me", new { fullName = "X", email = Admin })).StatusCode);

    private async Task<HttpClient> Con(string email)
    {
        var c = Client();
        var login = await (await Login(c, email, RexiApiFactory.Password)).Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task CampoConError(HttpClient c, object body, string campo)
    {
        var res = await c.PutAsJsonAsync("/api/v1/auth/me", body);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        Assert.True((await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty(campo, out _));
    }

    [Fact]
    public async Task Health_responde()
    {
        var res = await Client().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    private Task<HttpResponseMessage> Refresh(string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        req.Headers.Add("Cookie", $"rexi_refresh={token}");
        return factory.CreateClient(new() { HandleCookies = false }).SendAsync(req);
    }

    private static string CookieValue(HttpResponseMessage res)
    {
        var header = res.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith("rexi_refresh="));
        return header["rexi_refresh=".Length..header.IndexOf(';')];
    }
}
