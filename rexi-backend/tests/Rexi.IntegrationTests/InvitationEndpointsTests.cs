using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Enums;
using Rexi.Infrastructure.Identity;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class InvitationEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Residents = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/residents";

    private async Task<HttpClient> As(string email, string? password = null)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = password ?? RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    /// <summary>Registra al propietario y le pone un enlace conocido (el de verdad solo viaja en el correo).</summary>
    private async Task<string> Invite(string name, string email, string[] units, int expiresInDays = 7)
    {
        var admin = await As("admin@ejemplo.test");
        var ids = (await admin.GetFromJsonAsync<JsonElement>($"{Residents}/units")).EnumerateArray()
            .Where(u => units.Contains(u.GetProperty("label").GetString())).Select(u => u.GetProperty("id").GetString()).ToArray();
        var res = await admin.PostAsJsonAsync(Residents, new { name, document = $"CC {Random.Shared.Next(10000000, 99999999)}", phone = "300 000 0000", email, unitIds = ids });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var token = $"prueba-{Guid.NewGuid():N}";
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        foreach (var r in await db.Residents.Where(r => r.Email == email).ToListAsync())
        {
            r.InviteTokenHash = ResidentRules.Hash(token);
            r.InviteExpiresAt = DateTimeOffset.UtcNow.AddDays(expiresInDays);
        }
        await db.SaveChangesAsync();
        return token;
    }

    [Fact]
    public async Task Activar_la_cuenta_con_un_enlace_vigente()
    {
        var token = await Invite("Camila Prueba Díaz", "camila.prueba@example.com", ["B-201", "B-202"]);
        var anon = factory.CreateClient();
        var url = $"/api/v1/invitations/{token}";

        var inv = await anon.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("valid", inv.GetProperty("status").GetString());
        Assert.Equal("Camila Prueba Díaz", inv.GetProperty("name").GetString());
        Assert.Equal("Mirador del Sinú", inv.GetProperty("complex").GetString());
        Assert.Equal("B-201", inv.GetProperty("unit").GetString());
        Assert.Equal("owner", inv.GetProperty("relation").GetString());
        Assert.Equal("c***@example.com", inv.GetProperty("maskedEmail").GetString());
        Assert.False(inv.GetProperty("hasAccount").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync("/api/v1/invitations/no-existe")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await anon.PostAsync($"{url}/report", null)).StatusCode);

        // Sin autorizar ni contraseña de 8: no se activa.
        var mal = await anon.PostAsJsonAsync($"{url}/activate", new { acceptsData = false, password = "clave12" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mal.StatusCode);
        var errores = (await mal.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Para crear tu cuenta necesitas autorizar el uso de tus datos", errores.GetProperty("acceptsData")[0].GetString());
        Assert.Equal("Usa al menos 8 caracteres", errores.GetProperty("password")[0].GetString());

        // «No autorizo»: sin cuenta, y el enlace sigue sirviendo.
        Assert.Equal(HttpStatusCode.NoContent, (await anon.PostAsync($"{url}/decline", null)).StatusCode);
        var admin = await As("admin@ejemplo.test");
        var id = (await admin.GetFromJsonAsync<JsonElement>($"{Residents}?q=Camila Prueba")).GetProperty("items")[0].GetProperty("id").GetString();
        var ficha = await admin.GetFromJsonAsync<JsonElement>($"{Residents}/{id}");
        Assert.Equal("noAccount", ficha.GetProperty("account").GetString());
        Assert.Equal("declinedConsent", ficha.GetProperty("noAccountReason").GetString());
        Assert.Equal("valid", (await anon.GetFromJsonAsync<JsonElement>(url)).GetProperty("status").GetString());

        // Activa: cuenta con las dos unidades, autorización con fecha y hora, y ya puede ingresar.
        var ok = await anon.PostAsJsonAsync($"{url}/activate", new { acceptsData = true, password = "clave-camila" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var login = await anon.PostAsJsonAsync("/api/v1/auth/login", new { email = "camila.prueba@example.com", password = "clave-camila" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("used", (await anon.GetFromJsonAsync<JsonElement>(url)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await anon.PostAsJsonAsync($"{url}/activate", new { acceptsData = true, password = "clave-camila" })).StatusCode);
        Assert.Equal("active", (await admin.GetFromJsonAsync<JsonElement>($"{Residents}/{id}")).GetProperty("account").GetString());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var rows = await db.Residents.AsNoTracking().Where(r => r.Email == "camila.prueba@example.com").ToListAsync();
        Assert.All(rows, r => Assert.NotNull(r.DataConsentAt));
        var userId = rows[0].UserId!.Value;
        Assert.Equal(2, await db.UnitResidents.CountAsync(u => u.UserId == userId));
    }

    [Fact]
    public async Task Enlace_vencido_pide_uno_nuevo()
    {
        var token = await Invite("Darío Vencido Ruiz", "dario.vencido@example.com", ["B-203"], expiresInDays: -1);
        var anon = factory.CreateClient();
        var url = $"/api/v1/invitations/{token}";
        Assert.Equal("expired", (await anon.GetFromJsonAsync<JsonElement>(url)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await anon.PostAsJsonAsync($"{url}/activate", new { acceptsData = true, password = "clave-dario" })).StatusCode);
        var nuevo = await (await anon.PostAsync($"{url}/renew", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("d***@example.com", nuevo.GetProperty("maskedEmail").GetString());
        // El enlace anterior ya no sirve.
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task El_correo_ya_tiene_cuenta_y_agrega_la_unidad()
    {
        const string email = "doble.cuenta@example.com";
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            if (await users.FindByEmailAsync(email) is null)
            {
                var u = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Elena Doble Cuenta" };
                await users.CreateAsync(u, "clave-elena");
                await users.AddToRoleAsync(u, Roles.Owner);
            }
        }
        var token = await Invite("Elena Doble Cuenta", email, ["B-204"]);
        var anon = factory.CreateClient();
        var url = $"/api/v1/invitations/{token}";
        Assert.True((await anon.GetFromJsonAsync<JsonElement>(url)).GetProperty("hasAccount").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await anon.PostAsJsonAsync($"{url}/activate", new { acceptsData = true, password = "otra-clave" })).StatusCode);

        var vacia = await anon.PostAsJsonAsync($"{url}/add-unit", new { password = "" });
        Assert.Equal("Escribe tu contraseña", (await vacia.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("password")[0].GetString());
        var mala = await anon.PostAsJsonAsync($"{url}/add-unit", new { password = "no-es-esta" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mala.StatusCode);
        Assert.Equal("La contraseña no coincide. Revísala o recupera tu contraseña.", (await mala.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("password")[0].GetString());
        Assert.Equal(HttpStatusCode.OK, (await anon.PostAsJsonAsync($"{url}/add-unit", new { password = "clave-elena" })).StatusCode);
        Assert.Equal("used", (await anon.GetFromJsonAsync<JsonElement>(url)).GetProperty("status").GetString());
    }
}
