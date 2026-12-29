using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Expenses;
using Rexi.Domain.Expenses;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Control de gastos (openspec/changes/control-de-gastos): gastos con soporte, presupuesto, reporte, fondo de reserva e informe de asamblea.</summary>
[Collection(ApiCollection.Name)]
public class ExpensesEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<string> Category(HttpClient admin, string name) =>
        (await admin.GetFromJsonAsync<JsonElement>($"{Base}/expense-categories")).EnumerateArray()
            .First(c => c.GetProperty("name").GetString() == name).GetProperty("id").GetString()!;

    private static MultipartFormDataContent Form(string categoryId, string date, string amount, string description = "Aseo del mes", bool support = false)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(categoryId), "categoryId" }, { new StringContent(description), "description" },
            { new StringContent("Aseo Total"), "supplier" }, { new StringContent(date), "date" }, { new StringContent(amount), "amount" },
        };
        if (support) form.Add(new ByteArrayContent([0x25, 0x50, 0x44, 0x46]) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "support", "factura.pdf");
        return form;
    }

    private static async Task<JsonElement> Register(HttpClient admin, string categoryId, string date, string amount, bool support = false)
    {
        var res = await admin.PostAsync($"{Base}/expenses", Form(categoryId, date, amount, support: support));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.NotNull(res.Headers.Location);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Quita los gastos, el presupuesto, el fondo y las cuotas de prueba de un año, para no afectar otras pruebas.</summary>
    private async Task Clean(int year)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);
        await db.Expenses.Where(x => x.ComplexId == DevSeeder.DemoComplexId && x.ExpenseDate >= from && x.ExpenseDate <= to).ExecuteDeleteAsync();
        await db.BudgetLines.Where(x => x.ComplexId == DevSeeder.DemoComplexId && x.Year == year).ExecuteDeleteAsync();
        await db.ReserveFundSettings.Where(x => x.ComplexId == DevSeeder.DemoComplexId).ExecuteDeleteAsync();
        await db.Payments.Where(p => p.ComplexId == DevSeeder.DemoComplexId && p.PaidOn >= from && p.PaidOn <= to).ExecuteDeleteAsync();
        await db.Fees.Where(f => f.ComplexId == DevSeeder.DemoComplexId && f.Period.StartsWith($"{year}-")).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Solo_la_administradora_ve_los_gastos()
    {
        foreach (var email in new[] { "propietario@ejemplo.test", "porteria@ejemplo.test" })
        {
            var c = await As(email);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{Base}/expenses")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{Base}/budget")).StatusCode);
        }
    }

    [Fact]
    public async Task Las_categorias_inician_con_el_catalogo_y_se_pueden_agregar()
    {
        var admin = await As("admin@ejemplo.test");
        var list = await admin.GetFromJsonAsync<JsonElement>($"{Base}/expense-categories");
        var names = list.EnumerateArray().Select(c => c.GetProperty("name").GetString()).ToList();
        foreach (var n in new[] { "Aseo", "Vigilancia", "Ascensores", "Servicios públicos", "Mantenimiento", "Administración", "Seguros" }) Assert.Contains(n, names);

        var created = await admin.PostAsJsonAsync($"{Base}/expense-categories", new { name = "Jardinería 2022" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/expense-categories", new { name = "jardinería 2022" })).StatusCode);
        Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/expense-categories", new { name = " " })).StatusCode);
    }

    [Fact]
    public async Task Gasto_con_soporte_se_guarda_y_el_soporte_se_descarga()
    {
        var admin = await As("admin@ejemplo.test");
        try
        {
            var cat = await Category(admin, "Aseo");
            var x = await Register(admin, cat, "2022-03-10", "2500000", support: true);
            var e = x.GetProperty("expense");
            Assert.Equal("active", e.GetProperty("status").GetString());
            Assert.True(e.GetProperty("hasSupport").GetBoolean());
            Assert.Equal("Aseo", e.GetProperty("category").GetString());

            var file = await admin.GetAsync($"{Base}/expenses/{e.GetProperty("id").GetString()}/support");
            Assert.Equal(HttpStatusCode.OK, file.StatusCode);
            Assert.Equal("application/pdf", file.Content.Headers.ContentType!.MediaType);

            var month = await admin.GetFromJsonAsync<JsonElement>($"{Base}/expenses?month=2022-03");
            Assert.Equal(2_500_000m, month.GetProperty("total").GetDecimal());
        }
        finally { await Clean(2022); }
    }

    [Fact]
    public async Task Valor_o_fecha_invalidos_se_rechazan_con_errores_por_campo()
    {
        var admin = await As("admin@ejemplo.test");
        var cat = await Category(admin, "Aseo");
        var zero = await admin.PostAsync($"{Base}/expenses", Form(cat, "2022-03-10", "0"));
        Assert.Equal((HttpStatusCode)422, zero.StatusCode);
        Assert.Contains("amount", await zero.Content.ReadAsStringAsync());

        var future = await admin.PostAsync($"{Base}/expenses", Form(cat, DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd"), "1000"));
        Assert.Equal((HttpStatusCode)422, future.StatusCode);
        Assert.Contains("date", await future.Content.ReadAsStringAsync());

        var bad = Form(cat, "2022-03-10", "1000");
        bad.Add(new ByteArrayContent([1, 2, 3]), "support", "virus.exe");
        Assert.Equal((HttpStatusCode)422, (await admin.PostAsync($"{Base}/expenses", bad)).StatusCode);
    }

    [Fact]
    public async Task Corregir_un_gasto_deja_el_historial_y_anular_lo_saca_de_los_totales()
    {
        var admin = await As("admin@ejemplo.test");
        try
        {
            var cat = await Category(admin, "Vigilancia");
            var id = (await Register(admin, cat, "2022-04-05", "1000000")).GetProperty("expense").GetProperty("id").GetString()!;

            var edited = await admin.PutAsync($"{Base}/expenses/{id}", Form(cat, "2022-04-05", "1200000", "Vigilancia de abril"));
            Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
            var detail = await edited.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(1_200_000m, detail.GetProperty("expense").GetProperty("amount").GetDecimal());
            var events = detail.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("kind").GetString()).ToList();
            Assert.Equal(["created", "edited"], events);
            Assert.False(string.IsNullOrEmpty(detail.GetProperty("events")[1].GetProperty("by").GetString()));

            Assert.Equal((HttpStatusCode)422, (await admin.PostAsJsonAsync($"{Base}/expenses/{id}/void", new { reason = " " })).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{Base}/expenses/{id}/void", new { reason = "Factura duplicada" })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Base}/expenses/{id}/void", new { reason = "Otra vez" })).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync($"{Base}/expenses/{id}", Form(cat, "2022-04-05", "5", "x"))).StatusCode);

            var month = await admin.GetFromJsonAsync<JsonElement>($"{Base}/expenses?month=2022-04");
            Assert.Equal(0m, month.GetProperty("total").GetDecimal());
            var row = month.GetProperty("page").GetProperty("items")[0];
            Assert.Equal("voided", row.GetProperty("status").GetString());
            Assert.Equal("Factura duplicada", row.GetProperty("voidReason").GetString());

            // Deshacer la anulación: vuelve a sumar y queda en el historial.
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/expenses/{id}/undo", null)).StatusCode);
            Assert.Equal(1_200_000m, (await admin.GetFromJsonAsync<JsonElement>($"{Base}/expenses?month=2022-04")).GetProperty("total").GetDecimal());
            Assert.Equal("undone", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/expenses/{id}")).GetProperty("events").EnumerateArray().Last().GetProperty("kind").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/expenses/{id}/undo", null)).StatusCode);
        }
        finally { await Clean(2022); }
    }

    [Fact]
    public async Task Presupuesto_con_ejecucion_y_gasto_sin_presupuesto()
    {
        var admin = await As("admin@ejemplo.test");
        try
        {
            var aseo = await Category(admin, "Aseo");
            var seguros = await Category(admin, "Seguros");
            var saved = await admin.PutAsJsonAsync($"{Base}/budget/2022", new { lines = new[] { new { categoryId = aseo, amount = 30_000_000m } } });
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

            await Register(admin, aseo, "2022-02-10", "12000000");
            var noBudget = await Register(admin, seguros, "2022-02-11", "800000");
            Assert.True(noBudget.GetProperty("expense").GetProperty("noBudget").GetBoolean());

            var b = await admin.GetFromJsonAsync<JsonElement>($"{Base}/budget?year=2022");
            var rows = b.GetProperty("rows").EnumerateArray().ToDictionary(r => r.GetProperty("category").GetString()!);
            Assert.Equal(40, rows["Aseo"].GetProperty("percent").GetInt32());
            Assert.Equal(18_000_000m, rows["Aseo"].GetProperty("available").GetDecimal());
            Assert.True(rows["Seguros"].GetProperty("noBudget").GetBoolean());
            Assert.Equal(12_800_000m, b.GetProperty("totalExecuted").GetDecimal());

            Assert.Equal((HttpStatusCode)422, (await admin.PutAsJsonAsync($"{Base}/budget/2022", new { lines = new[] { new { categoryId = aseo, amount = -1m } } })).StatusCode);
        }
        finally { await Clean(2022); }
    }

    [Fact]
    public async Task Reporte_por_mes_incluye_los_meses_sin_gastos_y_el_recaudo()
    {
        var admin = await As("admin@ejemplo.test");
        try
        {
            var aseo = await Category(admin, "Aseo");
            var vig = await Category(admin, "Vigilancia");
            await Register(admin, aseo, "2022-01-15", "1000000");
            await Register(admin, vig, "2022-01-20", "2000000");
            await Register(admin, aseo, "2022-03-05", "500000");

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
                var unit = await db.Units.FirstAsync(u => u.ComplexId == DevSeeder.DemoComplexId && u.IsActive);
                db.Add(new Payment { ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, Amount = 50_000_000, PaidOn = new DateOnly(2022, 1, 10), Origin = PaymentOrigin.Direct, Status = PaymentStatus.Applied, ReportedByName = "Prueba" });
                await db.SaveChangesAsync();
            }

            var r = await admin.GetFromJsonAsync<JsonElement>($"{Base}/reports/expenses?from=2022-01&to=2022-03");
            var months = r.GetProperty("months").EnumerateArray().ToList();
            Assert.Equal(["2022-01", "2022-02", "2022-03"], months.Select(m => m.GetProperty("month").GetString()));
            Assert.Equal(3_000_000m, months[0].GetProperty("total").GetDecimal());
            Assert.Equal(50_000_000m, months[0].GetProperty("collected").GetDecimal());
            Assert.Equal(0m, months[1].GetProperty("total").GetDecimal());
            Assert.Equal(3_500_000m, r.GetProperty("total").GetDecimal());
            Assert.Equal(JsonValueKind.Null, r.GetProperty("reserve").ValueKind);

            Assert.Equal((HttpStatusCode)422, (await admin.GetAsync($"{Base}/reports/expenses?from=2022-03&to=2022-01")).StatusCode);

            // El fondo con 1 % suma $500.000 sobre $50.000.000 recaudados.
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"{Base}/budget/reserve-fund", new { kind = "percent", value = 1 })).StatusCode);
            var withFund = await admin.GetFromJsonAsync<JsonElement>($"{Base}/reports/expenses?from=2022-01&to=2022-03");
            var fund = withFund.GetProperty("reserve");
            Assert.Equal(500_000m, fund.GetProperty("months")[0].GetProperty("contribution").GetDecimal());
            Assert.Equal(500_000m, fund.GetProperty("balance").GetDecimal());

            Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"{Base}/budget/reserve-fund", new { kind = "none" })).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await admin.GetAsync($"{Base}/budget/reserve-fund")).StatusCode);
            Assert.Equal((HttpStatusCode)422, (await admin.PutAsJsonAsync($"{Base}/budget/reserve-fund", new { kind = "percent", value = 0 })).StatusCode);
        }
        finally { await Clean(2022); }
    }

    [Fact]
    public async Task El_informe_de_asamblea_suma_la_seccion_de_gastos_y_sin_gastos_sale_vacia()
    {
        var admin = await As("admin@ejemplo.test");
        try
        {
            var none = await admin.GetFromJsonAsync<JsonElement>($"{Base}/reports/assembly?from=2022-01&to=2022-12");
            Assert.Equal(JsonValueKind.Null, none.GetProperty("expenses").ValueKind);

            var aseo = await Category(admin, "Aseo");
            await admin.PutAsJsonAsync($"{Base}/budget/2022", new { lines = new[] { new { categoryId = aseo, amount = 10_000_000m } } });
            await Register(admin, aseo, "2022-05-10", "2500000");
            var r = await admin.GetFromJsonAsync<JsonElement>($"{Base}/reports/assembly?from=2022-01&to=2022-12");
            var e = r.GetProperty("expenses");
            Assert.Equal(2_500_000m, e.GetProperty("total").GetDecimal());
            Assert.Equal(25, e.GetProperty("executionPercent").GetInt32());
            Assert.Equal("Aseo", e.GetProperty("byCategory")[0].GetProperty("label").GetString());
            Assert.Equal("2022-05", r.GetProperty("dataSince").GetString());

            var pdf = await admin.PostAsJsonAsync($"{Base}/reports/assembly/pdf", new { from = "2022-01", to = "2022-12", notes = new Dictionary<string, string> { ["gastos"] = "Aseo dentro del presupuesto" } });
            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        }
        finally { await Clean(2022); }
    }

    [Fact]
    public async Task Las_categorias_iniciales_se_crean_una_vez_aunque_lleguen_peticiones_a_la_vez()
    {
        var complex = new Complex { Name = "Sin categorías", Nit = "900000000-1", Address = "Calle 1", City = "Montería", IsActive = false };
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        db.Complexes.Add(complex);
        await db.SaveChangesAsync();
        try
        {
            await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(async () =>
            {
                using var own = factory.Services.CreateScope();
                await own.ServiceProvider.GetRequiredService<IExpenseRepository>().AddMissingCategoriesAsync(complex.Id, ExpenseCatalog.Defaults, DateTimeOffset.UtcNow, default);
            })));
            var names = await db.ExpenseCategories.Where(c => c.ComplexId == complex.Id).Select(c => c.Name).ToListAsync();
            Assert.Equal(ExpenseCatalog.Defaults.Order(), names.Order());
        }
        finally
        {
            await db.ExpenseCategories.Where(c => c.ComplexId == complex.Id).ExecuteDeleteAsync();
            await db.Complexes.Where(c => c.Id == complex.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task El_reporte_no_hace_mas_consultas_cuando_hay_mas_gastos()
    {
        var admin = await As("admin@ejemplo.test");
        try
        {
            var aseo = await Category(admin, "Aseo");
            await Register(admin, aseo, "2022-06-01", "1000");
            var before = await Queries(admin);
            for (var i = 2; i <= 12; i++) await Register(admin, aseo, $"2022-06-{i:D2}", "1000");
            Assert.Equal(before, await Queries(admin));
        }
        finally { await Clean(2022); }
    }

    private async Task<int> Queries(HttpClient admin)
    {
        var counter = factory.Services.GetRequiredService<SqlCounter>();
        counter.Reset();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{Base}/reports/expenses?from=2022-01&to=2022-12")).StatusCode);
        return counter.Count;
    }
}
