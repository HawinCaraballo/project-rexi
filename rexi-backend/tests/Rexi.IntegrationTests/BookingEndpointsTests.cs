using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Finance;
using Rexi.Domain.Rules;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class BookingEndpointsTests(RexiApiFactory factory)
{
    private static readonly Guid Complex = DevSeeder.DemoComplexId;
    private static readonly string Zones = $"/api/v1/complexes/{Complex}/booking-zones";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);

    private static object ZoneBody(string name, int block, int notice, int cancel, int max, bool approval, int opens, int closes) => new
    {
        name, capacity = 10, blockHours = block, noticeDays = notice, cancelHours = cancel, maxPerMonth = max, requiresApproval = approval,
        schedule = Enumerable.Range(0, 7).Select(d => new { day = d, opens, closes }),
    };

    private static object Book(string zoneId, DateOnly date, int hour, int? people = 5) => new { zoneId, date = date.ToString("yyyy-MM-dd"), hour, people };

    private async Task<string> CreateZone(HttpClient admin, object body)
    {
        var res = await admin.PostAsJsonAsync(Zones, body);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Zonas_reservas_reglas_conflicto_cancelacion_y_bloqueo_de_fechas()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync("/api/v1/me/bookings/zones")).StatusCode);

        // CU-1.07.13: las zonas del ejemplo y la validación de una zona nueva.
        var list = await admin.GetFromJsonAsync<JsonElement>(Zones);
        Assert.Contains(list.GetProperty("zones").EnumerateArray(), z => z.GetProperty("name").GetString() == "Salón social" && z.GetProperty("requiresApproval").GetBoolean());
        Assert.Contains(list.GetProperty("closures").EnumerateArray(), c => c.GetProperty("reason").GetString() == "Pintura del salón");
        var invalid = await admin.PostAsJsonAsync(Zones, new { name = " ", blockHours = 2, noticeDays = 0, cancelHours = 2, maxPerMonth = 1, schedule = Array.Empty<object>() });
        var text = await invalid.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        Assert.Contains("Escribe el nombre", text);
        Assert.Contains("Escribe cuántas personas caben", text);
        Assert.Contains("Abre al menos un día", text);
        var shortDay = await admin.PostAsJsonAsync(Zones, ZoneBody("Corta", 4, 0, 2, 1, false, 10, 12));
        Assert.Contains("Debe caber al menos un bloque de 4 horas", await shortDay.Content.ReadAsStringAsync());

        var name = $"Piscina {Guid.NewGuid().ToString()[..6]}";
        var pool = await CreateZone(admin, ZoneBody(name, 2, 1, 2, 2, false, 8, 20));

        // CU-1.07.08: la zona, sus bloques y la antelación con el día desde el que se puede.
        var zones = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings/zones");
        Assert.False(zones.GetProperty("blockedByArrears").GetBoolean());
        Assert.Contains(zones.GetProperty("zones").EnumerateArray(), z => z.GetProperty("name").GetString() == name);
        var av = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/bookings/zones/{pool}/availability");
        var days = av.GetProperty("days").EnumerateArray().ToList();
        Assert.Equal(14, days.Count);
        Assert.Equal("notice", days[0].GetProperty("rule").GetProperty("kind").GetString());
        Assert.Equal(Today.AddDays(1).ToString("yyyy-MM-dd"), days[0].GetProperty("rule").GetProperty("from").GetString());
        Assert.Equal(JsonValueKind.Null, days[1].GetProperty("rule").ValueKind);
        Assert.Equal([8, 10, 12, 14, 16, 18], days[1].GetProperty("blocks").EnumerateArray().Select(b => b.GetProperty("hour").GetInt32()));

        var tomorrow = Today.AddDays(1);
        Assert.Contains("Elige la zona", await (await owner.PostAsJsonAsync("/api/v1/me/bookings", new { people = 2 })).Content.ReadAsStringAsync());
        Assert.Contains("Elige el día y la hora", await (await owner.PostAsJsonAsync("/api/v1/me/bookings", new { zoneId = pool, people = 2 })).Content.ReadAsStringAsync());
        Assert.Contains("Escribe cuántas personas van", await (await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, tomorrow, 8, null))).Content.ReadAsStringAsync());
        Assert.Contains("Caben hasta 10 personas", await (await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, tomorrow, 8, 11))).Content.ReadAsStringAsync());
        Assert.Contains("Elige otro día", await (await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, Today, 18))).Content.ReadAsStringAsync());

        var first = await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, tomorrow, 8));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var booking = await first.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("confirmed", booking.GetProperty("status").GetString());
        Assert.Equal(10, booking.GetProperty("endHour").GetInt32());

        // Gana el primero: la arrendataria de otra pestaña no toma el mismo bloque.
        var taken = await tenant.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, tomorrow, 8));
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Contains("Alguien reservó ese bloque justo antes que tú. Elige otro.", await taken.Content.ReadAsStringAsync());
        var after = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/bookings/zones/{pool}/availability");
        Assert.Equal("taken", after.GetProperty("days")[1].GetProperty("blocks")[0].GetProperty("state").GetString());

        // A nombre de la unidad: la arrendataria reserva otro bloque y la unidad llega al máximo de 2 al mes.
        Assert.Equal(HttpStatusCode.OK, (await tenant.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, tomorrow, 10))).StatusCode);
        var full = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/bookings/zones/{pool}/availability");
        var rule = full.GetProperty("days")[1].GetProperty("rule");
        Assert.Equal("maxPerMonth", rule.GetProperty("kind").GetString());
        Assert.Equal(2, rule.GetProperty("used").GetInt32());

        // CU-1.07.10: cancelar dentro del plazo libera el bloque y queda «Cancelaste la reserva».
        var id = booking.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/v1/me/bookings/{id}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/v1/me/bookings/{id}/cancel", null)).StatusCode);
        var mine = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings");
        var cancelled = mine.EnumerateArray().Single(b => b.GetProperty("id").GetString() == id);
        Assert.Equal("cancelled", cancelled.GetProperty("status").GetString());
        Assert.Equal("Cancelaste la reserva", cancelled.GetProperty("reason").GetString());
        Assert.Contains(mine.EnumerateArray(), b => b.GetProperty("note").ValueKind == JsonValueKind.String && b.GetProperty("note").GetString() == "Cumpleaños");

        // Con aprobación, queda pendiente y el bloque apartado.
        var put = await admin.PutAsJsonAsync($"{Zones}/{pool}", ZoneBody(name, 2, 1, 2, 3, true, 8, 20));
        Assert.True((await put.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requiresApproval").GetBoolean());
        var pending = await (await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(pool, tomorrow, 12))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pending", pending.GetProperty("status").GetString());

        // CU-1.07.14: validaciones, confirmación con las afectadas y cancelación con el motivo.
        string Url(string z) => $"{Zones}/{z}/closures";
        Assert.Contains("Elige la fecha", await (await admin.PostAsJsonAsync(Url(pool), new { reason = "x" })).Content.ReadAsStringAsync());
        Assert.Contains("Elige hoy o una fecha futura", await (await admin.PostAsJsonAsync(Url(pool), new { from = Today.AddDays(-1).ToString("yyyy-MM-dd"), reason = "x" })).Content.ReadAsStringAsync());
        Assert.Contains("Debe ser igual o después de «Desde»", await (await admin.PostAsJsonAsync(Url(pool), new { from = tomorrow.ToString("yyyy-MM-dd"), to = Today.ToString("yyyy-MM-dd"), reason = "x" })).Content.ReadAsStringAsync());
        Assert.Contains("Escribe el motivo. Lo ven los residentes", await (await admin.PostAsJsonAsync(Url(pool), new { from = tomorrow.ToString("yyyy-MM-dd") })).Content.ReadAsStringAsync());
        var ask = await admin.PostAsJsonAsync(Url(pool), new { from = tomorrow.ToString("yyyy-MM-dd"), reason = "Arreglo del techo" });
        Assert.Equal(HttpStatusCode.Conflict, ask.StatusCode);
        var problem = await ask.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("reservas-afectadas", problem.GetProperty("code").GetString());
        Assert.Equal(2, problem.GetProperty("affected").GetInt32());
        var closed = await (await admin.PostAsJsonAsync(Url(pool), new { from = tomorrow.ToString("yyyy-MM-dd"), reason = "Arreglo del techo", confirm = true }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, closed.GetProperty("cancelled").GetInt32());
        var byClosure = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings")).EnumerateArray().Single(b => b.GetProperty("id").GetString() == pending.GetProperty("id").GetString());
        Assert.Equal("Cancelada por la administración: Arreglo del techo", byClosure.GetProperty("reason").GetString());
        var shut = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/bookings/zones/{pool}/availability");
        Assert.All(shut.GetProperty("days")[1].GetProperty("blocks").EnumerateArray(), b => Assert.Equal("unavailable", b.GetProperty("state").GetString()));

        // Quitar el bloqueo, deshacer y quitar otra vez.
        var closure = closed.GetProperty("closure").GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{Zones}/closures/{closure}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Zones}/closures/{closure}/restore", null)).StatusCode);
        Assert.Contains((await admin.GetFromJsonAsync<JsonElement>(Zones)).GetProperty("closures").EnumerateArray(), c => c.GetProperty("id").GetString() == closure);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{Zones}/closures/{closure}")).StatusCode);
        var open = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/bookings/zones/{pool}/availability");
        Assert.Equal("free", open.GetProperty("days")[1].GetProperty("blocks")[0].GetProperty("state").GetString());

        // Fuera del plazo ya no se cancela: un bloque de mañana a las 0:00 empieza en menos de 24 horas.
        var court = await CreateZone(admin, ZoneBody($"Cancha {Guid.NewGuid().ToString()[..6]}", 1, 0, 24, 8, false, 0, 24));
        var late = await (await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(court, tomorrow, 0))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(late.GetProperty("canCancel").GetBoolean());
        var tooLate = await owner.PostAsync($"/api/v1/me/bookings/{late.GetProperty("id").GetString()}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, tooLate.StatusCode);
        Assert.Contains("Ya no se puede cancelar: el plazo era 24 horas antes.", await tooLate.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task La_mora_bloquea_reservas_nuevas_salvo_con_comprobante_en_validacion()
    {
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var zone = await CreateZone(admin, ZoneBody($"Kiosco {Guid.NewGuid().ToString()[..6]}", 1, 0, 2, 8, false, 0, 24));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var unit = await db.Residents.Where(r => r.Email == "propietario@ejemplo.test").Select(r => r.UnitId).FirstAsync();
        // CU-1.07.09: 2 cuotas vencidas de A-103 (periodos que ninguna otra prueba usa); se borran al final.
        var fees = new[] { "2020-01", "2020-02" }.Select(p => new Fee
        {
            ComplexId = Complex, UnitId = unit, Period = p, DueDate = new DateOnly(2020, int.Parse(p[5..]), 10), BaseAmount = 1000, CalculatedTotal = 1000,
            Total = 1000, Status = FeeStatus.Sent, SentAt = DateTimeOffset.UtcNow, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
        }).ToList();
        db.Fees.AddRange(fees);
        // CU-1.09.06: el bloqueo aplica después del aviso previo; aquí el aviso ya venció.
        var notice = new ArrearsNotice { ComplexId = Complex, UnitId = unit, RuleId = RuleCatalog.BlockBookings, NotifiedOn = Today.AddDays(-5), AppliesFrom = Today };
        db.ArrearsNotices.Add(notice);
        await db.SaveChangesAsync();
        try
        {
            var zones = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings/zones");
            Assert.True(zones.GetProperty("blockedByArrears").GetBoolean());
            var res = await owner.PostAsJsonAsync("/api/v1/me/bookings", Book(zone, Today.AddDays(2), 9));
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            Assert.Equal("reservas-bloqueadas-por-mora", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }
        finally
        {
            db.Fees.RemoveRange(fees);
            db.ArrearsNotices.RemoveRange(db.ArrearsNotices.Where(n => n.UnitId == unit));
            await db.SaveChangesAsync();
        }
        Assert.False((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings/zones")).GetProperty("blockedByArrears").GetBoolean());
    }
}
