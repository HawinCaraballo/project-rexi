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
        // Otra prueba puede haber dejado un comprobante en validación, que manda sobre la mora.
        Assert.Contains(account.GetProperty("status").GetString(), new[] { "overdue", "inValidation" });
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

    private static MultipartFormDataContent Receipt(string? fileName, string amount, string? paidOn, string? feeId = null)
    {
        var form = new MultipartFormDataContent();
        if (fileName is not null)
        {
            var file = new ByteArrayContent([0x25, 0x50, 0x44, 0x46]);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "file", fileName);
        }
        form.Add(new StringContent(amount), "amount");
        if (paidOn is not null) form.Add(new StringContent(paidOn), "paidOn");
        if (feeId is not null) form.Add(new StringContent(feeId), "feeId");
        return form;
    }

    [Fact]
    public async Task El_arrendatario_sube_el_comprobante_y_queda_en_validacion()
    {
        // CU-1.02.07-01 y -06: queda en la cuenta de A-103, a nombre de quien lo reporta, y no cambia el saldo.
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString();
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2026-04" })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{id}/fees/2026-04/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/2026-04/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }

        var tenant = await As("arrendatario@ejemplo.test");
        var before = await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        var april = before.GetProperty("fees").EnumerateArray().First(f => f.GetProperty("period").GetString() == "2026-04");
        var amount = april.GetProperty("pending").GetDecimal();

        var res = await tenant.PostAsync("/api/v1/me/account/receipts",
            Receipt("comprobante.pdf", amount.ToString(System.Globalization.CultureInfo.InvariantCulture), "2026-04-10", april.GetProperty("id").GetString()));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var after = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("inValidation", after.GetProperty("status").GetString());
        Assert.True(after.GetProperty("validatingAmount").GetDecimal() >= amount);
        Assert.Equal(before.GetProperty("balanceDue").GetDecimal(), after.GetProperty("balanceDue").GetDecimal());
    }

    [Fact]
    public async Task El_comprobante_sin_archivo_o_sin_fecha_no_se_acepta()
    {
        // CU-1.02.07-02.
        var owner = await As("propietario@ejemplo.test");
        var noFile = await owner.PostAsync("/api/v1/me/account/receipts", Receipt(null, "1000", "2026-04-10"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noFile.StatusCode);
        Assert.Contains("Elige la foto o el PDF del comprobante", await noFile.Content.ReadAsStringAsync());

        var noDate = await owner.PostAsync("/api/v1/me/account/receipts", Receipt("c.pdf", "1000", null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noDate.StatusCode);
        Assert.Contains("Elige la fecha del pago", await noDate.Content.ReadAsStringAsync());

        var wrongType = await owner.PostAsync("/api/v1/me/account/receipts", Receipt("c.exe", "1000", "2026-04-10"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongType.StatusCode);
    }
}
