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

/// <summary>E09 › CU-1.09.06: las reglas de mora avisan primero, bloquean después y se levantan al salir del umbral.</summary>
[Collection(ApiCollection.Name)]
public class ArrearsBlockEndpointsTests(RexiApiFactory factory)
{
    private static readonly Guid Complex = DevSeeder.DemoComplexId;
    private static readonly string Rules = $"/api/v1/complexes/{Complex}/rules";
    private static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    [Fact]
    public async Task Las_reglas_de_mora_avisan_bloquean_y_se_levantan()
    {
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var unit = await db.Residents.Where(r => r.Email == "propietario@ejemplo.test").Select(r => r.UnitId).FirstAsync();

        // Una visita registrada antes del bloqueo: portería la niega cuando el bloqueo aplica.
        var visit = await (await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "frequent", visitorName = "Yolanda Pacheco Ruiz", days = new[] { 0, 1, 2, 3, 4, 5, 6 }, from = "00:00", to = "23:59" }))
            .Content.ReadFromJsonAsync<JsonElement>();

        // 2 cuotas vencidas de A-103 en periodos que ninguna otra prueba usa; se borran al final.
        var fees = new[] { "2018-01", "2018-02" }.Select(p => new Fee
        {
            ComplexId = Complex, UnitId = unit, Period = p, DueDate = new DateOnly(2018, int.Parse(p[5..]), 10), BaseAmount = 1000, CalculatedTotal = 1000,
            Total = 1000, Status = FeeStatus.Sent, SentAt = DateTimeOffset.UtcNow, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
        }).ToList();
        db.Fees.AddRange(fees);
        await db.SaveChangesAsync();
        try
        {
            // Activar la regla avisa hoy y el bloqueo aplica desde hoy + 5 días; mientras tanto registra visitantes.
            Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Rules}/bloquear-visitantes", new { active = true, confirmBylaws = true })).StatusCode);
            var notices = await db.ArrearsNotices.AsNoTracking().Where(n => n.UnitId == unit).ToListAsync();
            Assert.Contains(notices, n => n.RuleId == RuleCatalog.BlockVisitors && n.AppliesFrom == Today.AddDays(5));
            Assert.Contains(notices, n => n.RuleId == RuleCatalog.BlockBookings);
            Assert.False((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/visits/rules")).GetProperty("blockedByArrears").GetBoolean());

            // Pasó el aviso.
            await db.ArrearsNotices.Where(n => n.UnitId == unit).ExecuteUpdateAsync(s => s.SetProperty(n => n.AppliesFrom, Today));
            var rules = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/visits/rules");
            Assert.True(rules.GetProperty("blockedByArrears").GetBoolean());
            Assert.Equal(2, rules.GetProperty("overdueToBlock").GetInt32());
            var blocked = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "frequent", visitorName = "Otra visita", days = new[] { 1 }, from = "07:00", to = "09:00" });
            Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
            var problem = await blocked.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("visitantes-bloqueados-por-mora", problem.GetProperty("code").GetString());
            Assert.StartsWith("Mientras tengas 2 cuotas vencidas", problem.GetProperty("title").GetString());
            Assert.True((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings/zones")).GetProperty("blockedByArrears").GetBoolean());

            // Portería: la visita nueva no entra, solo una urgencia; la llamada no se registra.
            var match = (await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/search?q={visit.GetProperty("shortCode").GetString()}")).GetProperty("matches")[0];
            Assert.Equal("denied", match.GetProperty("outcome").GetString());
            Assert.Equal("Comunicarse con la administración", match.GetProperty("note").GetString());
            Assert.True(match.GetProperty("emergency").GetBoolean());
            Assert.False(match.GetProperty("canEnter").GetBoolean());
            Assert.True((await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/units/{unit}")).GetProperty("visitorsBlocked").GetBoolean());
            Assert.Equal(HttpStatusCode.Conflict, (await guard.PostAsJsonAsync("/api/v1/gate/quick-visits", new { unitId = unit, visitorName = "Sin QR", durationHours = 4 })).StatusCode);
            Assert.Equal("Elige el motivo", (await (await guard.PostAsJsonAsync("/api/v1/gate/emergencies", new { unitId = unit }))
                .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("reason")[0].GetString());
            var emergency = await (await guard.PostAsJsonAsync("/api/v1/gate/emergencies", new { unitId = unit, name = "Yolanda Pacheco Ruiz", reason = "Salud" }))
                .Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("emergency", emergency.GetProperty("kind").GetString());
            Assert.Equal("Yolanda Pacheco Ruiz | Salud", emergency.GetProperty("who").GetString());

            // Al residente nunca se le niega la entrada; sin la regla de la nota, portería no ve nada de mora.
            var resident = (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/search?q=99000 00103")).GetProperty("matches")[0];
            Assert.Equal("authorized", resident.GetProperty("outcome").GetString());
            Assert.Equal(JsonValueKind.Null, resident.GetProperty("note").ValueKind);

            // Subir el umbral a 3 cuotas: la unidad sale y los bloqueos se levantan de inmediato.
            Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Rules}/cuotas-para-bloquear", new { value = 3 })).StatusCode);
            Assert.False((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/visits/rules")).GetProperty("blockedByArrears").GetBoolean());
            Assert.False(await db.ArrearsNotices.AnyAsync(n => n.UnitId == unit));
        }
        finally
        {
            await admin.PatchAsJsonAsync($"{Rules}/cuotas-para-bloquear", new { value = 2 });
            await admin.PatchAsJsonAsync($"{Rules}/bloquear-visitantes", new { active = false });
            db.Fees.RemoveRange(fees);
            await db.SaveChangesAsync();
            await db.ArrearsNotices.Where(n => n.UnitId == unit).ExecuteDeleteAsync();
            await owner.PostAsync($"/api/v1/me/visits/{visit.GetProperty("id").GetString()}/cancel", null);
        }
    }

    [Fact]
    public async Task Los_cupos_y_la_duracion_salen_de_las_reglas()
    {
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Rules}/duracion-visita", new { value = 8 })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Rules}/cupo-visitantes", new { value = 10 })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"{Rules}/documento-visitante", new { active = true })).StatusCode);
            var rules = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/visits/rules");
            Assert.Equal(8, rules.GetProperty("maxHours").GetInt32());
            Assert.Equal(10, rules.GetProperty("parkingTotal").GetInt32());
            Assert.True(rules.GetProperty("requireDocument").GetBoolean());

            var tomorrow = Today.AddDays(1).ToString("yyyy-MM-dd");
            var res = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "oneTime", visitorName = "Ana Lucía Mercado", date = tomorrow, time = "09:00", durationHours = 12 });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
            var errors = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.Equal("El conjunto pide el documento del visitante", errors.GetProperty("visitorDocument")[0].GetString());

            res = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "oneTime", visitorName = "Ana Lucía Mercado", visitorDocument = "1067000777", date = tomorrow, time = "09:00", durationHours = 12 });
            Assert.Equal("Máximo 8 horas", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("durationHours")[0].GetString());

            var ok = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "oneTime", visitorName = "Ana Lucía Mercado", visitorDocument = "1067000777", date = tomorrow, time = "09:00", durationHours = 4 });
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            var visit = await ok.Content.ReadFromJsonAsync<JsonElement>();
            // Extender: hasta 8 horas desde el inicio.
            var start = visit.GetProperty("startsAt").GetDateTimeOffset();
            Assert.Equal(start.AddHours(8), visit.GetProperty("extendUntil").GetDateTimeOffset());
            await owner.PostAsync($"/api/v1/me/visits/{visit.GetProperty("id").GetString()}/cancel", null);
        }
        finally
        {
            await admin.PatchAsJsonAsync($"{Rules}/duracion-visita", new { value = 24 });
            await admin.PatchAsJsonAsync($"{Rules}/cupo-visitantes", new { value = 6 });
            await admin.PatchAsJsonAsync($"{Rules}/documento-visitante", new { active = false });
        }
    }

    private static string[] Ids(JsonElement arrears, string list) =>
        arrears.GetProperty(list).EnumerateArray().Select(e => e.GetString()!).ToArray();

    /// <summary>CU-1.02.06-03 y -04: Mi cuenta dice qué bloquea la mora, desde cuándo y si está suspendido.</summary>
    [Fact]
    public async Task Mi_cuenta_explica_los_bloqueos_por_mora()
    {
        var owner = await As("propietario@ejemplo.test");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var unit = await db.Residents.Where(r => r.Email == "propietario@ejemplo.test").Select(r => r.UnitId).FirstAsync();

        var admin = await As("admin@ejemplo.test");
        async Task<JsonElement> Arrears() => (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("arrears");
        // El estado de cuenta de la administradora trae la misma mora de la unidad.
        async Task<JsonElement> AdminArrears() =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{Complex}/accounts/{unit}")).GetProperty("account").GetProperty("arrears");

        // Sin mora: la regla de reservas viene activa y no bloquea nada.
        var arrears = await Arrears();
        Assert.Equal(2, arrears.GetProperty("overdueToBlock").GetInt32());
        Assert.Equal(5, arrears.GetProperty("noticeDays").GetInt32());
        Assert.Equal([RuleCatalog.BlockBookings], Ids(arrears, "rules"));
        Assert.Empty(Ids(arrears, "blocked"));
        Assert.Empty(Ids(arrears, "upcoming"));
        Assert.Equal(JsonValueKind.Null, arrears.GetProperty("appliesFrom").ValueKind);
        Assert.Empty(Ids(await AdminArrears(), "blocked"));

        var fees = new[] { "2018-03", "2018-04" }.Select(p => new Fee
        {
            ComplexId = Complex, UnitId = unit, Period = p, DueDate = new DateOnly(2018, int.Parse(p[5..]), 10), BaseAmount = 1000, CalculatedTotal = 1000,
            Total = 1000, Status = FeeStatus.Sent, SentAt = DateTimeOffset.UtcNow, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
        }).ToList();
        db.Fees.AddRange(fees);
        await db.SaveChangesAsync();
        var receipt = new Payment
        {
            ComplexId = Complex, UnitId = unit, Amount = 2000, PaidOn = Today, Origin = PaymentOrigin.ResidentReceipt,
            Status = PaymentStatus.InValidation, ReportedByName = "Prueba",
        };
        try
        {
            // Llegó al umbral y la tarea diaria aún no avisa: el bloqueo vendría en 5 días.
            arrears = await Arrears();
            Assert.Equal([RuleCatalog.BlockBookings], Ids(arrears, "upcoming"));
            Assert.Empty(Ids(arrears, "blocked"));
            Assert.Equal(Today.AddDays(5), DateOnly.Parse(arrears.GetProperty("appliesFrom").GetString()!));

            // Pasó el aviso: bloquea reservas.
            db.ArrearsNotices.Add(new ArrearsNotice { ComplexId = Complex, UnitId = unit, RuleId = RuleCatalog.BlockBookings, NotifiedOn = Today.AddDays(-5), AppliesFrom = Today });
            await db.SaveChangesAsync();
            arrears = await Arrears();
            Assert.Equal([RuleCatalog.BlockBookings], Ids(arrears, "blocked"));
            Assert.Empty(Ids(arrears, "upcoming"));
            Assert.Empty(Ids(arrears, "suspended"));
            Assert.Equal([RuleCatalog.BlockBookings], Ids(await AdminArrears(), "blocked"));

            // Un comprobante en validación lo suspende.
            db.Payments.Add(receipt);
            await db.SaveChangesAsync();
            arrears = await Arrears();
            Assert.Empty(Ids(arrears, "blocked"));
            Assert.Equal([RuleCatalog.BlockBookings], Ids(arrears, "suspended"));
            var adminArrears = await AdminArrears();
            Assert.Empty(Ids(adminArrears, "blocked"));
            Assert.Equal([RuleCatalog.BlockBookings], Ids(adminArrears, "suspended"));
        }
        finally
        {
            db.Payments.RemoveRange(db.Payments.Where(p => p.Id == receipt.Id));
            db.Fees.RemoveRange(fees);
            await db.SaveChangesAsync();
            await db.ArrearsNotices.Where(n => n.UnitId == unit).ExecuteDeleteAsync();
        }
    }
}
