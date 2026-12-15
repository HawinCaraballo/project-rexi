using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class FeesEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> Admin()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email = "admin@ejemplo.test", password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<string> ComplexWithUnits(HttpClient c, string name, bool withUnits = true)
    {
        var res = await c.PostAsJsonAsync("/api/v1/complexes", new
        {
            name, nit = "900.000.099-1", address = "Calle 1 # 2-3", city = "Montería", feeMethod = "coefficient", annualBudget = 120_000_000,
        });
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        if (!withUnits) return id;
        var csv = "Torre;Número de unidad;Coeficiente\nTorre A;101;25 %\nTorre A;102;25 %\nTorre B;101;25 %\nTorre B;102;25 %\n";
        var form = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "file", "e.csv" } };
        var up = await c.PostAsync($"/api/v1/complexes/{id}/imports", form);
        var importId = (await up.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        (await c.PostAsync($"/api/v1/imports/{importId}/confirm", null)).EnsureSuccessStatusCode();
        return id;
    }

    [Fact]
    public async Task Sin_unidades_no_se_puede_generar()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Sin Unidades", withUnits: false);

        var req = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/requirements");
        Assert.False(req.GetProperty("ready").GetBoolean());
        Assert.Equal("importar", req.GetProperty("reasons")[0].GetProperty("fix").GetString());

        var preview = await c.GetAsync($"/api/v1/complexes/{id}/fees/preview?period=2027-01");
        Assert.Equal(HttpStatusCode.Conflict, preview.StatusCode);
        var problem = await preview.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("requisitos-pendientes", problem.GetProperty("code").GetString());
        Assert.Equal("Aún no se pueden generar cuotas", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Coeficientes_descuadrados_dicen_donde_se_corrige()
    {
        // CU-1.02.01-01: la suma da 99,80 %. (Sin presupuesto no se puede crear el conjunto; ese motivo se prueba en FeeRequirementsTests.)
        var c = await Admin();
        var res = await c.PostAsJsonAsync("/api/v1/complexes", new
        {
            name = "Conjunto Bloqueado", nit = "900.000.098-1", address = "Calle 1 # 2-3", city = "Montería", feeMethod = "coefficient", annualBudget = 120_000_000,
        });
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { newTowerName = "Torre A", number = "101", coefficient = 99.8m, confirmUnbalanced = true }))
            .EnsureSuccessStatusCode();

        var req = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/requirements");
        var reasons = req.GetProperty("reasons").EnumerateArray().ToDictionary(r => r.GetProperty("code").GetString()!);
        Assert.Equal("Los coeficientes suman 99,80 %. Deben quedar entre 99,99 % y 100,01 %.", reasons["coeficientes-descuadrados"].GetProperty("message").GetString());
        Assert.Equal("estructura", reasons["coeficientes-descuadrados"].GetProperty("fix").GetString());
        Assert.Single(reasons);
        Assert.Equal(HttpStatusCode.Conflict, (await c.GetAsync($"/api/v1/complexes/{id}/fees/preview?period=2027-01")).StatusCode);
    }

    [Fact]
    public async Task Unidad_nueva_a_mitad_de_mes_y_cambio_de_cuota_no_tocan_lo_generado()
    {
        // CU-1.02.02-06 y CU-1.01.02-06, con cuota fija para no descuadrar coeficientes.
        var c = await Admin();
        var body = new { name = "Edificio Cuota Fija", nit = "900.000.097-1", address = "Calle 1 # 2-3", city = "Cereté", feeMethod = "fixed", fixedMonthlyFee = 560_000, paymentDeadlineDay = 10 };
        var id = (await (await c.PostAsJsonAsync("/api/v1/complexes", body)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { newTowerName = "Torre A", number = "101" })).EnsureSuccessStatusCode();
        var gen = await (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2027-03" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, gen.GetProperty("created").GetInt32());
        Assert.Equal("2027-03-10", gen.GetProperty("dueDate").GetString());

        var towerId = (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure")).GetProperty("towers")[0].GetProperty("id").GetString();
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { towerId, number = "102" })).EnsureSuccessStatusCode();
        var preview = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period=2027-03");
        Assert.Equal(1, preview.GetProperty("alreadyGenerated").GetInt32());
        Assert.Equal("102", preview.GetProperty("rows").EnumerateArray().Single().GetProperty("number").GetString());

        // Cambia la cuota: lo ya generado conserva su valor y lo próximo usa el nuevo.
        (await c.PutAsJsonAsync($"/api/v1/complexes/{id}", body with { fixedMonthlyFee = 600_000 })).EnsureSuccessStatusCode();
        var marzo = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period=2027-03");
        Assert.Equal(560_000m, marzo.EnumerateArray().Single().GetProperty("total").GetDecimal());
        var restante = await (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2027-03" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, restante.GetProperty("created").GetInt32());
        Assert.Equal(1, restante.GetProperty("skipped").GetInt32());
        Assert.Equal(600_000m, restante.GetProperty("totalAmount").GetDecimal());
    }

    [Fact]
    public async Task Vista_previa_generar_sin_duplicar_y_anular()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Cuotas");
        Assert.True((await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/requirements")).GetProperty("ready").GetBoolean());

        var preview = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period=2027-01");
        Assert.Equal("2027-01-15", preview.GetProperty("dueDate").GetString());
        Assert.Equal(4, preview.GetProperty("rows").GetArrayLength());
        Assert.Equal(2_500_000m, preview.GetProperty("rows")[0].GetProperty("total").GetDecimal());
        Assert.Equal(10_000_000m, preview.GetProperty("totalAmount").GetDecimal());
        var ajustada = preview.GetProperty("rows")[0].GetProperty("unitId").GetString();

        var gen = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new
        {
            period = "2027-01",
            adjustments = new[] { new { unitId = ajustada, total = 2_000_000, reason = "Acuerdo de pago aprobado por el consejo" } },
        });
        Assert.Equal(HttpStatusCode.OK, gen.StatusCode);
        var r = await gen.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, r.GetProperty("created").GetInt32());
        Assert.Equal(1, r.GetProperty("adjusted").GetInt32());
        Assert.Equal(9_500_000m, r.GetProperty("totalAmount").GetDecimal());
        Assert.Equal("draft", r.GetProperty("status").GetString());

        // Generar otra vez no duplica; la vista previa ya no tiene unidades por generar.
        var again = await (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2027-01" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, again.GetProperty("created").GetInt32());
        Assert.Equal(4, again.GetProperty("skipped").GetInt32());
        var after = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period=2027-01");
        Assert.Equal(0, after.GetProperty("rows").GetArrayLength());
        Assert.Equal(4, after.GetProperty("alreadyGenerated").GetInt32());
        Assert.Equal("draft", after.GetProperty("existingStatus").GetString());

        var list = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period=2027-01");
        Assert.Equal(4, list.GetArrayLength());
        var adj = list.EnumerateArray().Single(f => f.GetProperty("adjusted").GetBoolean());
        Assert.Equal(2_500_000m, adj.GetProperty("calculatedTotal").GetDecimal());
        Assert.Equal(2_000_000m, adj.GetProperty("total").GetDecimal());

        // Anular el borrador: no se borra, y el mes vuelve a quedar por generar.
        var voided = await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-01/void-draft", null);
        Assert.Equal(4, (await voided.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("voided").GetInt32());
        Assert.Equal(4, (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period=2027-01")).GetProperty("rows").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-01/void-draft", null)).StatusCode);
    }

    [Fact]
    public async Task Ajuste_sin_motivo_y_mes_invalido_responden_422()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Validaciones");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.GetAsync($"/api/v1/complexes/{id}/fees/preview?period=2027-13")).StatusCode);

        var preview = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period=2027-02");
        var unit = preview.GetProperty("rows")[0].GetProperty("unitId").GetString();
        var res = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new
        {
            period = "2027-02", adjustments = new[] { new { unitId = unit, total = 100, reason = "" } },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        Assert.Contains("Escribe el motivo del ajuste", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Enviar_recibos_pasa_el_borrador_a_enviado_sin_duplicar()
    {
        // CU-1.02.05-01: los recibos salen en segundo plano; el avance llega a «4 de 4».
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Envío");
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2027-03" })).EnsureSuccessStatusCode();

        var start = await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-03/send", null);
        start.EnsureSuccessStatusCode();
        Assert.Equal(4, (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("total").GetInt32());

        JsonElement progress = default;
        for (var i = 0; i < 50; i++)
        {
            progress = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/2027-03/dispatch");
            if (progress.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }
        Assert.Equal("completed", progress.GetProperty("status").GetString());
        Assert.Equal(4, progress.GetProperty("sent").GetInt32());

        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period=2027-03");
        Assert.All(fees.EnumerateArray(), f => Assert.Equal("sent", f.GetProperty("status").GetString()));

        // Repetirla no reenvía: responde el resultado.
        var again = await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-03/send", null);
        again.EnsureSuccessStatusCode();
        Assert.Equal("completed", (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        // Ya enviadas, no hay borrador que anular.
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-03/void-draft", null)).StatusCode);
    }

    [Fact]
    public async Task Sin_borrador_no_hay_recibos_que_enviar()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Sin Borrador");
        var res = await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-04/send", null);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
