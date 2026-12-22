using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Finance;
using Rexi.Domain.Finance;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Interés de mora y recordatorios de pago (openspec/changes/interes-de-mora).</summary>
[Collection(ApiCollection.Name)]
public class LateInterestEndpointsTests(RexiApiFactory factory)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).Date);

    private static async Task<HttpClient> As(HttpClient c, string email)
    {
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<Guid> Complex(HttpClient c, string name)
    {
        var res = await c.PostAsJsonAsync("/api/v1/complexes", new
            { name, nit = "900.000.077-1", address = "Calle 1 # 2-3", city = "Cereté", feeMethod = "fixed", fixedMonthlyFee = 400_000, paymentDeadlineDay = 10 });
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { newTowerName = "Torre A", number = "101" })).EnsureSuccessStatusCode();
        return id;
    }

    private async Task<Guid> OverdueFee(Guid complexId, int days)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var unit = await db.Units.FirstAsync(u => u.ComplexId == complexId);
        var fee = new Fee
        {
            ComplexId = complexId, UnitId = unit.Id, Period = "2026-01", DueDate = Today.AddDays(-days),
            BaseAmount = 400_000, CalculatedTotal = 400_000, Total = 400_000, Status = FeeStatus.Sent, SentAt = DateTimeOffset.UtcNow,
        };
        db.Fees.Add(fee);
        db.LateInterestSettings.Add(new LateInterestSetting
        {
            ComplexId = complexId, Kind = LateInterestKind.MonthlyPercent, Value = 1.5m, MaxMonthlyPercent = 2,
            StartsOn = Today.AddDays(-60), ByName = "x", CreatedAt = DateTimeOffset.UtcNow.AddDays(-60),
        });
        await db.SaveChangesAsync();
        return unit.Id;
    }

    [Fact]
    public async Task Viene_apagado_se_valida_la_tasa_maxima_y_queda_en_el_historial()
    {
        var c = await As(factory.CreateClient(), "admin@ejemplo.test");
        var id = await Complex(c, "Conjunto Mora");
        var url = $"/api/v1/complexes/{id}/late-interest";
        var start = await c.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("off", start.GetProperty("kind").GetString());
        Assert.Equal(5, start.GetProperty("reminderDays").GetInt32());
        Assert.Equal(2m, start.GetProperty("maxMonthlyPercent").GetDecimal());

        var high = await c.PutAsJsonAsync(url, new { kind = "monthlyPercent", value = 2.5 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, high.StatusCode);
        Assert.Contains("La tasa máxima legal es 2 % mensual simple", await high.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PutAsJsonAsync(url, new { kind = "fixedPerDay", value = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PutAsJsonAsync(url, new { value = 1 })).StatusCode);

        var ok = await (await c.PutAsJsonAsync(url, new { kind = "monthlyPercent", value = 1.5, reminderDays = 3 })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Today.ToString("yyyy-MM-dd"), ok.GetProperty("startsOn").GetString());
        var history = (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/rules/history")).EnumerateArray().Select(h => h.GetProperty("change").GetString()).ToList();
        Assert.Contains("De Sin interés a 1,5 % mensual simple", history);
        Assert.Contains("A 3 días antes", history);

        // Guardar lo mismo no deja otro registro.
        await c.PutAsJsonAsync(url, new { kind = "monthlyPercent", value = 1.5, reminderDays = 3 });
        Assert.Equal(history.Count, (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/rules/history")).GetArrayLength());
    }

    [Fact]
    public async Task Sin_tasa_maxima_definida_no_se_activa_y_el_residente_no_entra()
    {
        var noLimit = factory.WithWebHostBuilder(b => b.UseSetting("LateInterest:MaxMonthlyPercent", ""));
        var c = await As(noLimit.CreateClient(), "admin@ejemplo.test");
        var id = await Complex(c, "Conjunto Sin Tasa");
        var url = $"/api/v1/complexes/{id}/late-interest";
        Assert.Equal(HttpStatusCode.Conflict, (await c.PutAsJsonAsync(url, new { kind = "monthlyPercent", value = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync(url, new { kind = "off", reminderDays = 8 })).StatusCode);

        var resident = await As(factory.CreateClient(), "propietario@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task La_cuota_siguiente_cobra_el_interes_una_sola_vez_y_anular_lo_libera()
    {
        var c = await As(factory.CreateClient(), "admin@ejemplo.test");
        var id = await Complex(c, "Conjunto Interés");
        var unit = await OverdueFee(id, 15);

        // La cuenta explica lo que corre hoy, sin sumarlo al saldo.
        var account = (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/accounts/{unit}")).GetProperty("account");
        Assert.Equal(400_000m, account.GetProperty("balanceDue").GetDecimal());
        var pending = account.GetProperty("pendingLateInterest");
        Assert.Equal(3_000m, pending.GetProperty("amount").GetDecimal());
        var line = pending.GetProperty("lines").EnumerateArray().Single();
        Assert.Equal((15, 400_000m, 1.5m), (line.GetProperty("days").GetInt32(), line.GetProperty("base").GetDecimal(), line.GetProperty("value").GetDecimal()));

        async Task<JsonElement> Preview(string period) =>
            (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/preview?period={period}")).GetProperty("rows")[0];
        Assert.Equal(3_000m, (await Preview("2027-02")).GetProperty("lateInterest").GetDecimal());

        async Task<decimal> Generate(string period) => (await (await c.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period }))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalAmount").GetDecimal();
        Assert.Equal(403_000m, await Generate("2027-02"));
        Assert.Equal(0m, (await Preview("2027-03")).GetProperty("lateInterest").GetDecimal());

        (await c.PostAsync($"/api/v1/complexes/{id}/fees/2027-02/void-draft", null)).EnsureSuccessStatusCode();
        Assert.Equal(403_000m, await Generate("2027-02"));
    }

    [Fact]
    public async Task Los_recordatorios_salen_una_vez_y_no_a_quien_pago()
    {
        // Una unidad propia: las cuotas y pagos de otras pruebas no cambian el resultado.
        var id = await Complex(await As(factory.CreateClient(), "admin@ejemplo.test"), "Conjunto Recordatorios");
        var owner = await As(factory.CreateClient(), "propietario@ejemplo.test");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var userId = (await db.Residents.AsNoTracking().FirstAsync(r => r.Email == "propietario@ejemplo.test")).UserId;
        var unit = await db.Units.AsNoTracking().FirstAsync(u => u.ComplexId == id);
        var me = new Resident { ComplexId = id, UnitId = unit.Id, UserId = userId, FullName = "x", Document = "CC 1", Account = ResidentAccount.Active };
        Fee New(string period, int days) => new()
            { ComplexId = me.ComplexId, UnitId = me.UnitId, Period = period, DueDate = Today.AddDays(days), BaseAmount = 380_000, CalculatedTotal = 380_000, Total = 380_000, Status = FeeStatus.Sent };
        // Los periodos 2031 no chocan con otras pruebas. La primera queda pagada: no se avisa.
        Fee paid = New("2031-01", -2), overdue = New("2031-02", -1), soon = New("2031-03", 5), later = New("2031-04", 6);
        var payment = new Payment
        {
            ComplexId = me.ComplexId, UnitId = me.UnitId, Amount = 380_000, PaidOn = Today, Status = PaymentStatus.Applied, Origin = PaymentOrigin.Direct,
            ReportedByName = "x", CreatedAt = DateTimeOffset.UtcNow,
        };
        db.AddRange(me, paid, overdue, soon, later, payment);
        await db.SaveChangesAsync();
        try
        {
            await sender.Send(new SendPaymentRemindersCommand(me.ComplexId));
            await sender.Send(new SendPaymentRemindersCommand(me.ComplexId));
            var inbox = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications?pageSize=100")).GetProperty("items").EnumerateArray()
                .Select(n => (Title: n.GetProperty("title").GetString(), Body: n.GetProperty("body").GetString()!)).ToList();
            Assert.Contains("febrero de 2031 por $ 380.000", Assert.Single(inbox, n => n.Title == "Tu cuota venció").Body);
            Assert.Contains("marzo de 2031 por $ 380.000 vence el", Assert.Single(inbox, n => n.Title == "Tu cuota está por vencer").Body);
        }
        finally
        {
            db.Payments.Remove(payment);
            db.Residents.Remove(me);
            db.Fees.RemoveRange(paid, overdue, soon, later);
            await db.Notifications.Where(n => n.Title == "Tu cuota venció" || n.Title == "Tu cuota está por vencer").ExecuteDeleteAsync();
            await db.SaveChangesAsync();
        }
    }
}
