using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Finance;
using Rexi.Domain.Parcels;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Panel de inicio de la administradora: recaudo, cartera, PQRS, portería y encomiendas, solo con cifras.</summary>
[Collection(ApiCollection.Name)]
public class DashboardEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Url = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/dashboard";
    private static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);
    private static string Month(DateOnly d) => $"{d.Year:D4}-{d.Month:D2}";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    [Fact]
    public async Task El_panel_suma_la_plata_lo_pendiente_y_la_porteria()
    {
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync(Url)).StatusCode);

        var admin = await As("admin@ejemplo.test");
        var before = await admin.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal(Month(Today), before.GetProperty("month").GetString());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var unit = await db.Units.FirstAsync(u => u.ComplexId == DevSeeder.DemoComplexId && u.IsActive);
        var now = DateTimeOffset.UtcNow;
        var fee = new Fee
        {
            ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, Period = Month(Today), DueDate = Today.AddDays(20),
            BaseAmount = 500_000, CalculatedTotal = 500_000, Total = 500_000, Status = FeeStatus.Sent, SentAt = now,
        };
        var pay = new Payment
        {
            ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, Amount = 200_000, PaidOn = Today, Origin = PaymentOrigin.Direct,
            Status = PaymentStatus.Applied, ReportedByName = "Prueba",
        };
        // Una encomienda de hace 4 días sin entregar y una visita adentro con el horario vencido.
        var parcel = new Parcel { ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, Kind = ParcelKind.Package, ArrivedAt = now.AddDays(-4), RegisteredBy = Guid.NewGuid() };
        var visit = new Visit
        {
            ComplexId = DevSeeder.DemoComplexId, UnitId = unit.Id, ResidentUserId = Guid.NewGuid(), Kind = VisitKind.OneTime, VisitorName = "Visita de prueba",
            ShortCode = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(), QrToken = Guid.NewGuid().ToString("N"),
            StartsAt = now.AddHours(-3), EndsAt = now.AddHours(-1), EnteredAt = now.AddHours(-2),
        };
        db.AddRange(fee, pay, parcel, visit);
        await db.SaveChangesAsync();
        try
        {
            var after = await admin.GetFromJsonAsync<JsonElement>(Url);

            // Recaudo: los tres meses, del más antiguo al actual; el actual suma la cuota y el pago.
            var months = after.GetProperty("collection").EnumerateArray().ToList();
            Assert.Equal([Month(Today.AddMonths(-2)), Month(Today.AddMonths(-1)), Month(Today)], months.Select(m => m.GetProperty("month").GetString()));
            decimal Current(JsonElement r, string field) =>
                r.GetProperty("collection").ValueKind == JsonValueKind.Null ? 0 : r.GetProperty("collection")[2].GetProperty(field).GetDecimal();
            Assert.Equal(500_000m, Current(after, "billed") - Current(before, "billed"));
            Assert.Equal(200_000m, Current(after, "collected") - Current(before, "collected"));
            Assert.NotEqual(JsonValueKind.Null, after.GetProperty("portfolio").ValueKind);

            int Delta(string field) => after.GetProperty(field).GetInt32() - before.GetProperty(field).GetInt32();
            Assert.Equal(1, Delta("parcelsPending"));
            Assert.Equal(1, Delta("parcelsUncollected"));
            Assert.Equal(1, Delta("visitorsInside"));
            Assert.Equal(1, Delta("visitsOverdue"));
            Assert.Equal(0, Delta("pqrsUnanswered"));
            Assert.True(after.GetProperty("pqrsUnanswered").GetInt32() >= after.GetProperty("pqrsOverdue").GetInt32());

            // Solo cifras: sin nombres ni unidades.
            var text = await admin.GetStringAsync(Url);
            foreach (var personal in new[] { "Visita de prueba", unit.Number, "unitId" })
                Assert.DoesNotContain(personal, text, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            db.RemoveRange(fee, pay, parcel, visit);
            await db.SaveChangesAsync();
        }
    }
}
