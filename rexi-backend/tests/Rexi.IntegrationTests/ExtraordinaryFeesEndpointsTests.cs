using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Finance;
using Rexi.Infrastructure.Finance;

namespace Rexi.IntegrationTests;

/// <summary>Cuotas extraordinarias (openspec/changes/cuota-extraordinaria): reparto, cobro en la cuota, editar y cancelar.</summary>
[Collection(ApiCollection.Name)]
public class ExtraordinaryFeesEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> Admin()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email = "admin@ejemplo.test", password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    /// <summary>Cuatro unidades de 25 % y presupuesto de $120.000.000: la base es $2.500.000 por unidad.</summary>
    private static async Task<string> ComplexWithUnits(HttpClient c, string name, string nit)
    {
        var res = await c.PostAsJsonAsync("/api/v1/complexes", new
        {
            name, nit, address = "Calle 1 # 2-3", city = "Montería", feeMethod = "coefficient", annualBudget = 120_000_000,
        });
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var csv = "Torre;Número de unidad;Coeficiente\nTorre A;101;25 %\nTorre A;102;25 %\nTorre B;101;25 %\nTorre B;102;25 %\n";
        var form = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "file", "e.csv" } };
        var up = await c.PostAsync($"/api/v1/complexes/{id}/imports", form);
        var importId = (await up.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        (await c.PostAsync($"/api/v1/imports/{importId}/confirm", null)).EnsureSuccessStatusCode();
        return id;
    }

    /// <summary>Primer día de un mes futuro (la fecha de cobro no puede ser pasada).</summary>
    private static (DateOnly Date, string Period) Future(int monthsAhead)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var d = new DateOnly(today.Year, today.Month, 1).AddMonths(monthsAhead);
        return (d, $"{d.Year:D4}-{d.Month:D2}");
    }

    private static object Body(string name, DateOnly date, string split, decimal amount) =>
        new { name, reason = "Reparación de la fachada", actReference = "Acta 5 de 2027", chargeDate = date.ToString("yyyy-MM-dd"), split, amount };

    private static async Task<JsonElement> Create(HttpClient c, string complexId, object body)
    {
        var res = await c.PostAsJsonAsync($"/api/v1/complexes/{complexId}/extraordinary-fees", body);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.NotNull(res.Headers.Location);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Reparto_por_coeficiente_suma_el_total_y_se_cobra_en_la_cuota_del_mes()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Coeficiente", "900.000.201-1");
        var (date, period) = Future(3);

        var fee = await Create(c, id, Body("Fachada", date, "byCoefficient", 10_000_000));
        Assert.Equal(4, fee.GetProperty("units").GetInt32());
        Assert.Equal(10_000_000, fee.GetProperty("totalAmount").GetDecimal());
        Assert.Equal("active", fee.GetProperty("status").GetString());
        Assert.True(fee.GetProperty("canEdit").GetBoolean());

        var preview = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period={period}");
        Assert.All(preview.GetProperty("rows").EnumerateArray(), r =>
        {
            Assert.Equal(2_500_000, r.GetProperty("extraordinary").GetDecimal());
            Assert.Equal(5_000_000, r.GetProperty("total").GetDecimal());
        });

        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}");
        Assert.Equal(4, fees.GetArrayLength());
        Assert.All(fees.EnumerateArray(), f =>
        {
            Assert.Equal(2_500_000, f.GetProperty("extraordinary").GetDecimal());
            Assert.Equal("Fachada", f.GetProperty("extraordinaryItems")[0].GetProperty("name").GetString());
            Assert.Equal(5_000_000, f.GetProperty("total").GetDecimal());
        });

        var listed = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/extraordinary-fees");
        Assert.False(listed[0].GetProperty("canEdit").GetBoolean());
        Assert.True(listed[0].GetProperty("canCancel").GetBoolean());
    }

    [Fact]
    public async Task Valor_fijo_por_unidad()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Fijo", "900.000.202-1");
        var (date, period) = Future(3);

        var fee = await Create(c, id, Body("Cámaras", date, "fixedPerUnit", 50_000));
        Assert.Equal(200_000, fee.GetProperty("totalAmount").GetDecimal());

        var preview = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period={period}");
        Assert.All(preview.GetProperty("rows").EnumerateArray(), r => Assert.Equal(50_000, r.GetProperty("extraordinary").GetDecimal()));
    }

    [Fact]
    public async Task Valor_o_fecha_invalidos_dan_422_por_campo_y_no_crean_nada()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Invalido", "900.000.203-1");
        var (date, _) = Future(3);

        var zero = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees", Body("Fachada", date, "byCoefficient", 0));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, zero.StatusCode);
        Assert.True((await zero.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("amount", out _));

        // Menos de un peso se guardaría como $ 0.
        var cents = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees", Body("Fachada", date, "fixedPerUnit", 0.4m));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cents.StatusCode);
        Assert.True((await cents.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("amount", out _));

        var past = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees", Body("Fachada", new DateOnly(2020, 1, 1), "byCoefficient", 1_000_000));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, past.StatusCode);
        Assert.True((await past.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("chargeDate", out _));

        Assert.Equal(0, (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/extraordinary-fees")).GetArrayLength());
    }

    [Fact]
    public async Task Un_mes_con_cuotas_no_admite_una_extraordinaria_nueva()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Mes Con Cuotas", "900.000.204-1");
        var (date, period) = Future(3);
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();

        var res = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees", Body("Fachada", date, "byCoefficient", 1_000_000));
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact]
    public async Task Periodo_sin_extraordinaria_no_cambia()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Otro Mes", "900.000.205-1");
        var (date, _) = Future(3);
        var (_, otherPeriod) = Future(4);
        await Create(c, id, Body("Fachada", date, "byCoefficient", 10_000_000));

        var preview = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period={otherPeriod}");
        Assert.All(preview.GetProperty("rows").EnumerateArray(), r =>
        {
            Assert.Equal(0, r.GetProperty("extraordinary").GetDecimal());
            Assert.Equal(2_500_000, r.GetProperty("total").GetDecimal());
        });
    }

    [Fact]
    public async Task Dos_extraordinarias_en_el_mismo_periodo_se_suman_y_se_listan_por_nombre()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Dos", "900.000.206-1");
        var (date, period) = Future(3);
        await Create(c, id, Body("Fachada", date, "fixedPerUnit", 100_000));
        await Create(c, id, Body("Cámaras", date, "fixedPerUnit", 50_000));

        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}");
        Assert.All(fees.EnumerateArray(), f =>
        {
            Assert.Equal(150_000, f.GetProperty("extraordinary").GetDecimal());
            Assert.Equal(["Cámaras", "Fachada"], f.GetProperty("extraordinaryItems").EnumerateArray().Select(i => i.GetProperty("name").GetString()!).Order().ToArray());
        });
    }

    [Fact]
    public async Task Cancelar_con_el_borrador_recalcula_las_cuotas_sin_ella()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Cancelar", "900.000.207-1");
        var (date, period) = Future(3);
        var fee = await Create(c, id, Body("Fachada", date, "byCoefficient", 10_000_000));
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();

        var feeId = fee.GetProperty("id").GetString();
        var cancel = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}/cancel", new { reason = "La asamblea lo retiró" });
        cancel.EnsureSuccessStatusCode();
        var cancelled = await cancel.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("cancelled", cancelled.GetProperty("status").GetString());
        Assert.Equal("La asamblea lo retiró", cancelled.GetProperty("cancelReason").GetString());

        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}");
        Assert.All(fees.EnumerateArray(), f =>
        {
            Assert.Equal(0, f.GetProperty("extraordinary").GetDecimal());
            Assert.Equal(2_500_000, f.GetProperty("total").GetDecimal());
        });

        Assert.Equal(HttpStatusCode.Conflict,
            (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}/cancel", new { })).StatusCode);
    }

    [Fact]
    public async Task Anular_el_borrador_libera_la_extraordinaria_para_la_cuota_regenerada()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Regenerar", "900.000.208-1");
        var (date, period) = Future(3);
        await Create(c, id, Body("Fachada", date, "fixedPerUnit", 100_000));
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        (await c.PostAsync($"/api/v1/complexes/{id}/fees/{period}/void-draft", null)).EnsureSuccessStatusCode();

        // Con el borrador anulado la extraordinaria vuelve a poder editarse y la cuota nueva la toma otra vez.
        Assert.True((await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/extraordinary-fees"))[0].GetProperty("canEdit").GetBoolean());
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}");
        Assert.Equal(4, fees.GetArrayLength());
        Assert.All(fees.EnumerateArray(), f => Assert.Equal(100_000, f.GetProperty("extraordinary").GetDecimal()));
    }

    [Fact]
    public async Task Editar_recalcula_el_reparto_solo_antes_de_estar_en_una_cuota()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Editar", "900.000.209-1");
        var (date, period) = Future(3);
        var fee = await Create(c, id, Body("Fachada", date, "byCoefficient", 10_000_000));
        var feeId = fee.GetProperty("id").GetString();

        var edit = await c.PutAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}", Body("Fachada y techo", date, "fixedPerUnit", 300_000));
        edit.EnsureSuccessStatusCode();
        var edited = await edit.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Fachada y techo", edited.GetProperty("name").GetString());
        Assert.Equal(1_200_000, edited.GetProperty("totalAmount").GetDecimal());

        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,
            (await c.PutAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}", Body("Otra", date, "fixedPerUnit", 1))).StatusCode);
    }

    [Fact]
    public async Task Ya_enviada_no_se_edita_ni_se_cancela_y_queda_cobrada()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Enviada", "900.000.210-1");
        var (date, period) = Future(3);
        var fee = await Create(c, id, Body("Fachada", date, "fixedPerUnit", 100_000));
        var feeId = fee.GetProperty("id").GetString();
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        (await c.PostAsync($"/api/v1/complexes/{id}/fees/{period}/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/{period}/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }

        var cancel = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}/cancel", new { });
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Equal("Ya se cobró", (await cancel.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Conflict,
            (await c.PutAsJsonAsync($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}", Body("Otra", date, "fixedPerUnit", 1))).StatusCode);

        var got = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/extraordinary-fees/{feeId}");
        Assert.Equal("charged", got.GetProperty("status").GetString());
        Assert.False(got.GetProperty("canCancel").GetBoolean());
    }

    [Fact]
    public async Task Mi_cuenta_muestra_la_extraordinaria_con_su_nombre()
    {
        // El propietario de ejemplo vive en el conjunto de ejemplo; se usa un mes lejano para no mezclarse con otras pruebas.
        var admin = await Admin();
        var id = (await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes")).EnumerateArray()
            .First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString()!;
        await Create(admin, id, Body("Cámaras de seguridad", new DateOnly(2031, 5, 10), "fixedPerUnit", 40_000));
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2031-05" })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{id}/fees/2031-05/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/2031-05/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }

        var owner = factory.CreateClient();
        var login = await owner.PostAsJsonAsync("/api/v1/auth/login", new { email = "propietario@ejemplo.test", password = RexiApiFactory.Password });
        owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        var fee = account.GetProperty("fees").EnumerateArray().First(f => f.GetProperty("period").GetString() == "2031-05");
        Assert.Equal(40_000, fee.GetProperty("extraordinary").GetDecimal());
        var item = fee.GetProperty("extraordinaryItems")[0];
        Assert.Equal("Cámaras de seguridad", item.GetProperty("name").GetString());
        Assert.Equal(40_000, item.GetProperty("amount").GetDecimal());

        // El recibo de la cuota la lleva con el mismo nombre (el PDF provisional es texto sin comprimir en Latin-1).
        var pdf = Encoding.Latin1.GetString(await owner.GetByteArrayAsync($"/api/v1/me/account/fees/{fee.GetProperty("id").GetString()}/receipt"));
        Assert.Contains("(Extraordinaria: Cámaras de seguridad)", pdf);
        Assert.Contains("($ 40.000)", pdf);
    }

    [Fact]
    public async Task La_vista_previa_dice_cuanto_paga_cada_unidad_sin_guardar_nada()
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, "Conjunto Extra Vista Previa", "900.000.211-1");
        var url = $"/api/v1/complexes/{id}/extraordinary-fees";

        // $ 10.000.001 entre cuatro partes iguales: el peso que sobra va a una sola unidad y la suma es exacta.
        var res = await c.PostAsJsonAsync($"{url}/preview", new { split = "byCoefficient", amount = 10_000_001 });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var preview = await res.Content.ReadFromJsonAsync<JsonElement>();
        var rows = preview.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(10_000_001, preview.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(["Torre A 101", "Torre A 102", "Torre B 101", "Torre B 102"], rows.Select(x => $"{x.GetProperty("towerName").GetString()} {x.GetProperty("number").GetString()}"));
        Assert.Equal(10_000_001, rows.Sum(x => x.GetProperty("amount").GetDecimal()));
        Assert.Equal(1, rows.Count(x => x.GetProperty("amount").GetDecimal() == 2_500_001));

        var fixedSplit = await (await c.PostAsJsonAsync($"{url}/preview", new { split = "fixedPerUnit", amount = 50_000 })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(200_000, fixedSplit.GetProperty("totalAmount").GetDecimal());

        var zero = await c.PostAsJsonAsync($"{url}/preview", new { split = "byCoefficient", amount = 0 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, zero.StatusCode);
        Assert.True((await zero.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("amount", out _));

        Assert.Equal(0, (await c.GetFromJsonAsync<JsonElement>(url)).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound,
            (await c.PostAsJsonAsync($"/api/v1/complexes/{Guid.NewGuid()}/extraordinary-fees/preview", new { split = "byCoefficient", amount = 1 })).StatusCode);
    }

    [Theory]
    [InlineData("editar", "900.000.212-1")]
    [InlineData("cancelar", "900.000.213-1")]
    public async Task Cambiarla_mientras_se_generan_las_cuotas_da_409_y_no_descuadra_nada(string accion, string nit)
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, $"Conjunto Extra Simultáneo {accion}", nit);
        var (date, period) = Future(3);
        var feeId = (await Create(c, id, Body("Fachada", date, "fixedPerUnit", 100_000))).GetProperty("id").GetString();

        // Las cuotas se generan justo entre que la edición (o la cancelación) lee la extraordinaria y guarda.
        var racing = With(async () => (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode());
        racing.DefaultRequestHeaders.Authorization = c.DefaultRequestHeaders.Authorization;
        var url = $"/api/v1/complexes/{id}/extraordinary-fees/{feeId}";
        var res = accion == "editar"
            ? await racing.PutAsJsonAsync(url, Body("Fachada", date, "fixedPerUnit", 300_000))
            : await racing.PostAsJsonAsync($"{url}/cancel", new { });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);

        await AssertInFees(c, id, url, period);
    }

    [Theory]
    [InlineData("editar", "900.000.214-1")]
    [InlineData("cancelar", "900.000.215-1")]
    public async Task Generar_las_cuotas_mientras_cambia_da_409_y_no_cobra_lo_anterior(string accion, string nit)
    {
        var c = await Admin();
        var id = await ComplexWithUnits(c, $"Conjunto Extra Generar {accion}", nit);
        var (date, period) = Future(3);
        var feeId = (await Create(c, id, Body("Fachada", date, "fixedPerUnit", 100_000))).GetProperty("id").GetString();
        var url = $"/api/v1/complexes/{id}/extraordinary-fees/{feeId}";

        var racing = With(async () => (accion == "editar"
            ? await c.PutAsJsonAsync(url, Body("Fachada", date, "fixedPerUnit", 300_000))
            : await c.PostAsJsonAsync($"{url}/cancel", new { })).EnsureSuccessStatusCode());
        racing.DefaultRequestHeaders.Authorization = c.DefaultRequestHeaders.Authorization;
        Assert.Equal(HttpStatusCode.Conflict, (await racing.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).StatusCode);

        // No quedó ninguna cuota con el valor viejo; al generar de nuevo toma lo vigente.
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}");
        Assert.Equal(4, fees.GetArrayLength());
        Assert.All(fees.EnumerateArray(), f => Assert.Equal(accion == "editar" ? 300_000 : 0, f.GetProperty("extraordinary").GetDecimal()));
    }

    private static async Task AssertInFees(HttpClient c, string id, string url, string period)
    {
        var fees = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}");
        Assert.Equal(4, fees.GetArrayLength());
        Assert.All(fees.EnumerateArray(), f =>
        {
            Assert.Equal(100_000, f.GetProperty("extraordinary").GetDecimal());
            Assert.Equal(100_000, f.GetProperty("extraordinaryItems")[0].GetProperty("amount").GetDecimal());
        });
        var got = await c.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("active", got.GetProperty("status").GetString());
        Assert.False(got.GetProperty("canEdit").GetBoolean());
    }

    /// <summary>La misma API, pero <paramref name="beforeSave"/> ocurre una vez, justo antes de que guarde.</summary>
    private HttpClient With(Func<Task> beforeSave)
    {
        var once = new Once(beforeSave);
        return factory.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddScoped(sp =>
            BeforeSaveProxy.Wrap(ActivatorUtilities.CreateInstance<FinanceRepository>(sp), once)))).CreateClient();
    }

    private sealed class Once(Func<Task> action)
    {
        private int _done;
        public Task RunAsync() => Interlocked.Exchange(ref _done, 1) == 0 ? action() : Task.CompletedTask;
    }

    /// <summary>Pasa todo al repositorio real y se mete solo antes de <c>SaveChangesAsync</c>.</summary>
    public class BeforeSaveProxy : DispatchProxy
    {
        private IFinanceRepository _inner = null!;
        private Once _once = null!;

        internal static IFinanceRepository Wrap(IFinanceRepository inner, object once)
        {
            var proxy = Create<IFinanceRepository, BeforeSaveProxy>();
            ((BeforeSaveProxy)(object)proxy)._inner = inner;
            ((BeforeSaveProxy)(object)proxy)._once = (Once)once;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.Name == nameof(IFinanceRepository.SaveChangesAsync) ? SaveAsync((CancellationToken)args![0]!) : method.Invoke(_inner, args);

        private async Task SaveAsync(CancellationToken ct)
        {
            await _once.RunAsync();
            await _inner.SaveChangesAsync(ct);
        }
    }

    [Fact]
    public async Task Un_conjunto_ajeno_no_se_ve()
    {
        var c = await Admin();
        var res = await c.GetAsync($"/api/v1/complexes/{Guid.NewGuid()}/extraordinary-fees");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
