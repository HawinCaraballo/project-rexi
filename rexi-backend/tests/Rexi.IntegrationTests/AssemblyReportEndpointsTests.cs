using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Finance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>E08 › CU-1.08.09: informe de asamblea con cifras agregadas, sin datos personales, y su PDF con notas.</summary>
[Collection(ApiCollection.Name)]
public class AssemblyReportEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Url = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/reports/assembly";
    private static readonly string Year = DateTime.UtcNow.Year.ToString("D4");

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    [Fact]
    public async Task Informe_del_año_sin_datos_personales_y_periodo_sin_datos()
    {
        var admin = await As("admin@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync($"{Url}?from={Year}-01&to={Year}-12")).StatusCode);

        // Rango al revés: el error va en «Hasta».
        var bad = await admin.GetAsync($"{Url}?from={Year}-12&to={Year}-10");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        var errors = (await bad.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Debe ser igual o después de «Desde»", errors.GetProperty("to")[0].GetString());

        var res = await admin.GetAsync($"{Url}?from={Year}-01&to={Year}-12");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        var r = JsonDocument.Parse(text).RootElement;
        Assert.True(r.GetProperty("pqrs").GetProperty("filed").GetInt32() > 0);
        Assert.True(r.GetProperty("zones").GetArrayLength() > 0);
        Assert.False(string.IsNullOrEmpty(r.GetProperty("dataSince").GetString()));

        // Sin nombres, unidades ni identificadores de unidad (CU-1.08.09-02).
        foreach (var personal in new[] { "Laura", "Galeano", "Carolina", "A-103", "unitId", "\"number\"" })
            Assert.DoesNotContain(personal, text, StringComparison.OrdinalIgnoreCase);

        // Un periodo sin datos: cada sección viene vacía, nunca en ceros.
        var empty = await admin.GetFromJsonAsync<JsonElement>($"{Url}?from=2020-01&to=2020-02");
        foreach (var section in new[] { "collection", "pqrs", "zones", "access" })
            Assert.Equal(JsonValueKind.Null, empty.GetProperty(section).ValueKind);
    }

    [Fact]
    public async Task Recaudo_y_cartera_agregados()
    {
        // Una cuota vencida de 2019 con un abono aplicado, en una unidad del conjunto; se borran al final.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var unit = await db.Units.FirstAsync(u => u.ComplexId == DevSeeder.DemoComplexId && u.IsActive);
        var fee = new Fee { ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, Period = "2019-03", DueDate = new DateOnly(2019, 3, 10), BaseAmount = 400_000, CalculatedTotal = 400_000, Total = 400_000, Status = FeeStatus.Sent };
        var pay = new Payment { ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, Amount = 300_000, PaidOn = new DateOnly(2019, 3, 5), Origin = PaymentOrigin.Direct, Status = PaymentStatus.Applied, ReportedByName = "Prueba" };
        db.AddRange(fee, pay);
        await db.SaveChangesAsync();
        try
        {
            var admin = await As("admin@ejemplo.test");
            var r = await admin.GetFromJsonAsync<JsonElement>($"{Url}?from=2019-01&to=2019-12");
            Assert.Equal(400_000m, r.GetProperty("collection").GetProperty("billed").GetDecimal());
            Assert.Equal(300_000m, r.GetProperty("collection").GetProperty("collected").GetDecimal());
            var p = r.GetProperty("portfolio");
            Assert.True(p.GetProperty("oneOverdue").GetInt32() + p.GetProperty("twoOrMore").GetInt32() >= 1);
            Assert.True(p.GetProperty("arrearsBalance").GetDecimal() >= 100_000m);
            Assert.Equal("2019-03", r.GetProperty("dataSince").GetString());
        }
        finally
        {
            db.RemoveRange(fee, pay);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Pdf_con_notas_por_sección()
    {
        var admin = await As("admin@ejemplo.test");
        var tooLong = await admin.PostAsJsonAsync($"{Url}/pdf", new { from = $"{Year}-01", to = $"{Year}-12", notes = new { recaudo = new string('a', 601) } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooLong.StatusCode);

        var note = "El recaudo subió frente al año pasado gracias a los recordatorios. " + string.Join(" ", Enumerable.Repeat("Detalle para la asamblea.", 15));
        var res = await admin.PostAsJsonAsync($"{Url}/pdf", new { from = $"{Year}-01", to = $"{Year}-12", notes = new { recaudo = note, zonas = "Se arregló el salón social." } });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("application/pdf", res.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"informe-asamblea-{Year}.pdf", res.Content.Headers.ContentDisposition?.FileNameStar ?? res.Content.Headers.ContentDisposition?.FileName);
        var pdf = Encoding.Latin1.GetString(await res.Content.ReadAsByteArrayAsync());
        Assert.StartsWith("%PDF-1.4", pdf);
        Assert.Contains("Nota para la asamblea", pdf);
        Assert.Contains("gracias a los recordatorios", pdf);
        Assert.Contains("Se arregló el salón social.", pdf);
        Assert.Contains("no reemplaza los estados financieros", pdf);

        var range = await admin.PostAsJsonAsync($"{Url}/pdf", new { from = $"{Year}-10", to = $"{Year}-12" });
        Assert.Equal($"informe-asamblea-{Year}-10-a-{Year}-12.pdf", range.Content.Headers.ContentDisposition?.FileNameStar ?? range.Content.Headers.ContentDisposition?.FileName);
    }
}
