using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AccountEndpointsTests(RexiApiFactory factory)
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
    public async Task El_residente_ve_solo_las_cuotas_enviadas_de_su_unidad()
    {
        // CU-1.02.06: el propietario de ejemplo vive en A-103 del conjunto de ejemplo.
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString();

        // Junio de 2026, enviada (ya vencida); julio de 2026, solo en borrador.
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2026-06" })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{id}/fees/2026-06/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/2026-06/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2026-07" })).EnsureSuccessStatusCode();

        var owner = await As("propietario@ejemplo.test");
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        Assert.Equal("103", account.GetProperty("number").GetString());
        Assert.Equal("owner", account.GetProperty("relation").GetString());
        var periods = account.GetProperty("fees").EnumerateArray().Select(f => f.GetProperty("period").GetString()).ToList();
        Assert.Contains("2026-06", periods);
        Assert.DoesNotContain("2026-07", periods);
        var june = account.GetProperty("fees").EnumerateArray().First(f => f.GetProperty("period").GetString() == "2026-06");
        Assert.True(june.GetProperty("overdue").GetBoolean());
        Assert.Equal("overdue", account.GetProperty("status").GetString());
        Assert.True(account.GetProperty("overdueCount").GetInt32() >= 1);

        var tenant = await As("arrendatario@ejemplo.test");
        Assert.Equal("tenant", (await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("relation").GetString());
    }

    [Fact]
    public async Task La_administradora_no_tiene_mi_cuenta()
    {
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/v1/me/account")).StatusCode);
    }
}
