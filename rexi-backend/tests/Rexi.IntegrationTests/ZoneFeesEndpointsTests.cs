using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Canon de zonas comunes (openspec/changes/canon-zonas-comunes): zona, reserva y cobro en la cuota.</summary>
[Collection(ApiCollection.Name)]
public class ZoneFeesEndpointsTests(RexiApiFactory factory)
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

    private static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);

    private static object ZoneBody(string name, decimal? canon) => new
    {
        name, capacity = 10, blockHours = 1, noticeDays = 0, cancelHours = 2, maxPerMonth = 30, requiresApproval = false,
        schedule = Enumerable.Range(0, 7).Select(d => new { day = d, opens = 0, closes = 24 }), canonAmount = canon,
    };

    private static async Task<string> Book(HttpClient owner, string zone, DateOnly date, int hour)
    {
        var res = await owner.PostAsJsonAsync("/api/v1/me/bookings", new { zoneId = zone, date = date.ToString("yyyy-MM-dd"), hour, people = 4 });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task Sql(FormattableString sql)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Database.ExecuteSqlInterpolatedAsync(sql);
    }

    [Fact]
    public async Task El_canon_se_valida_se_muestra_y_la_reserva_lo_congela()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var zones = $"{Base}/booking-zones";

        foreach (var bad in new decimal[] { -5, 0 })
        {
            var res = await admin.PostAsJsonAsync(zones, ZoneBody("Salón inválido", bad));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
            Assert.Contains("Escribe un canon mayor que cero o déjalo vacío", await res.Content.ReadAsStringAsync());
        }

        var free = await (await admin.PostAsJsonAsync(zones, ZoneBody($"Terraza {Guid.NewGuid().ToString()[..6]}", null))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, free.GetProperty("canonAmount").GetDecimal());

        var name = $"Salón {Guid.NewGuid().ToString()[..6]}";
        var zone = await (await admin.PostAsJsonAsync(zones, ZoneBody(name, 80_000))).Content.ReadFromJsonAsync<JsonElement>();
        var id = zone.GetProperty("id").GetString()!;
        Assert.Equal(80_000, zone.GetProperty("canonAmount").GetDecimal());

        var seen = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings/zones")).GetProperty("zones").EnumerateArray().Single(z => z.GetProperty("id").GetString() == id);
        Assert.Equal(80_000, seen.GetProperty("canonAmount").GetDecimal());

        var bookingId = await Book(owner, id, Today.AddDays(1), 8);
        // Sube el canon: la reserva anterior conserva el suyo y las nuevas usan el nuevo.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"{zones}/{id}", ZoneBody(name, 100_000))).StatusCode);
        var mine = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings");
        Assert.Equal(80_000, mine.EnumerateArray().Single(b => b.GetProperty("id").GetString() == bookingId).GetProperty("fee").GetDecimal());
        var second = await (await owner.PostAsJsonAsync("/api/v1/me/bookings", new { zoneId = id, date = Today.AddDays(1).ToString("yyyy-MM-dd"), hour = 10, people = 4 })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(100_000, second.GetProperty("fee").GetDecimal());
    }

    [Fact]
    public async Task Solo_las_reservas_realizadas_entran_a_la_cuota_y_una_sola_vez()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var zones = $"{Base}/booking-zones";
        var name = $"Gimnasio {Guid.NewGuid().ToString()[..6]}";
        var zone = (await (await admin.PostAsJsonAsync(zones, ZoneBody(name, 50_000))).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        var unitId = account.GetProperty("unitId").GetString()!;

        var realized = await Book(owner, zone, Today.AddDays(1), 8);
        var future = await Book(owner, zone, Today.AddDays(2), 8);
        var cancelled = await Book(owner, zone, Today.AddDays(3), 8);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/v1/me/bookings/{cancelled}/cancel", null)).StatusCode);
        // La primera ya ocurrió (hace 3 días); la cancelada también habría ocurrido, pero no se cobra.
        var r = Guid.Parse(realized);
        var c = Guid.Parse(cancelled);
        var past = Today.AddDays(-3);
        await Sql($"UPDATE bookings.bookings SET date = {past} WHERE id = {r}");
        await Sql($"UPDATE bookings.bookings SET date = {past} WHERE id = {c}");

        var period = "2033-03";
        var preview = await admin.GetFromJsonAsync<JsonElement>($"{Base}/fees/preview?period={period}");
        var row = preview.GetProperty("rows").EnumerateArray().Single(x => x.GetProperty("unitId").GetString() == unitId);
        Assert.Equal(50_000, row.GetProperty("zoneFee").GetDecimal());

        (await admin.PostAsJsonAsync($"{Base}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fee = (await admin.GetFromJsonAsync<JsonElement>($"{Base}/fees?period={period}")).EnumerateArray().Single(f => f.GetProperty("unitId").GetString() == unitId);
        Assert.Equal(50_000, fee.GetProperty("zoneFee").GetDecimal());
        Assert.Equal(name, fee.GetProperty("zoneFeeItems")[0].GetProperty("zone").GetString());
        Assert.Equal(fee.GetProperty("base").GetDecimal() + 50_000, fee.GetProperty("total").GetDecimal());

        // Anular el borrador la suelta; al regenerar entra una sola vez.
        (await admin.PostAsync($"{Base}/fees/{period}/void-draft", null)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"{Base}/fees/generate", new { period })).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"{Base}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var again = (await admin.GetFromJsonAsync<JsonElement>($"{Base}/fees?period={period}")).EnumerateArray()
            .Single(f => f.GetProperty("unitId").GetString() == unitId && f.GetProperty("status").GetString() == "draft");
        Assert.Equal(50_000, again.GetProperty("zoneFee").GetDecimal());

        (await admin.PostAsync($"{Base}/fees/{period}/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"{Base}/fees/{period}/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            Assert.NotNull((await db.Bookings.AsNoTracking().SingleAsync(b => b.Id == r)).ChargedAt);
            Assert.Null((await db.Bookings.AsNoTracking().SingleAsync(b => b.Id == Guid.Parse(future))).FeeId);
            Assert.Null((await db.Bookings.AsNoTracking().SingleAsync(b => b.Id == c)).FeeId);
        }

        var line = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("fees").EnumerateArray().Single(f => f.GetProperty("period").GetString() == period);
        Assert.Equal(50_000, line.GetProperty("zoneFee").GetDecimal());
        Assert.Equal(1, line.GetProperty("zoneFeeItems").GetArrayLength());

        // El mes siguiente no la vuelve a cobrar.
        var next = await admin.GetFromJsonAsync<JsonElement>($"{Base}/fees/preview?period=2033-04");
        Assert.Equal(0, next.GetProperty("rows").EnumerateArray().Single(x => x.GetProperty("unitId").GetString() == unitId).GetProperty("zoneFee").GetDecimal());
    }
}
