using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Bookings;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>E07 › CU-1.07.11 y .12: la administradora aprueba, rechaza, cancela y deshace; las pendientes sin respuesta se cancelan solas.</summary>
[Collection(ApiCollection.Name)]
public class AdminBookingEndpointsTests(RexiApiFactory factory)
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

    /// <summary>Zona con aprobación, abierta todo el día en bloques de 1 hora y sin antelación.</summary>
    private static async Task<string> ApprovalZone(HttpClient admin)
    {
        var res = await admin.PostAsJsonAsync($"{Base}/booking-zones", new
        {
            name = $"Terraza {Guid.NewGuid().ToString()[..6]}", capacity = 10, blockHours = 1, noticeDays = 0, cancelHours = 2, maxPerMonth = 12,
            requiresApproval = true, schedule = Enumerable.Range(0, 7).Select(d => new { day = d, opens = 0, closes = 24 }),
        });
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static async Task<string> Request(HttpClient owner, string zone, DateOnly date, int hour)
    {
        var res = await owner.PostAsJsonAsync("/api/v1/me/bookings", new { zoneId = zone, date = date.ToString("yyyy-MM-dd"), hour, people = 4, note = "Asado" });
        var b = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("pending", b.GetProperty("status").GetString());
        return b.GetProperty("id").GetString()!;
    }

    private static async Task<JsonElement> Mine(HttpClient owner, string id) =>
        (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/bookings")).EnumerateArray().Single(b => b.GetProperty("id").GetString() == id);

    [Fact]
    public async Task Aprobar_rechazar_cancelar_y_deshacer()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync($"{Base}/bookings/pending")).StatusCode);

        var zone = await ApprovalZone(admin);
        var day = Today.AddDays(3);
        var id = await Request(owner, zone, day, 10);

        // Por aprobar: la pendiente con la unidad y la nota.
        var pending = await admin.GetFromJsonAsync<JsonElement>($"{Base}/bookings/pending");
        var row = pending.EnumerateArray().Single(b => b.GetProperty("id").GetString() == id);
        Assert.Equal("A-103", row.GetProperty("unit").GetString());
        Assert.Equal("Asado", row.GetProperty("note").GetString());

        // Aprobar y deshacer: vuelve a «Por aprobar».
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/bookings/{id}/approve", null)).StatusCode);
        Assert.Equal("confirmed", (await Mine(owner, id)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/bookings/{id}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/bookings/{id}/undo", null)).StatusCode);
        Assert.Equal("pending", (await Mine(owner, id)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/bookings/{id}/undo", null)).StatusCode);

        // Rechazar pide el motivo; el residente lo ve.
        var empty = await admin.PostAsJsonAsync($"{Base}/bookings/{id}/reject", new { reason = " " });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        Assert.Contains("Escribe el motivo", await empty.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{Base}/bookings/{id}/reject", new { reason = "La zona está en mantenimiento esa fecha" })).StatusCode);
        var rejected = await Mine(owner, id);
        Assert.Equal("rejected", rejected.GetProperty("status").GetString());
        Assert.Equal("Rechazada por la administración: la zona está en mantenimiento esa fecha", rejected.GetProperty("reason").GetString());
        Assert.DoesNotContain((await admin.GetFromJsonAsync<JsonElement>($"{Base}/bookings/pending")).EnumerateArray(), b => b.GetProperty("id").GetString() == id);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/bookings/{id}/undo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/bookings/{id}/approve", null)).StatusCode);

        // CU-1.07.12: el calendario del mes, filtrado por zona.
        Assert.Contains("Elige el mes", await (await admin.GetAsync($"{Base}/bookings?month=diciembre")).Content.ReadAsStringAsync());
        var month = await admin.GetFromJsonAsync<JsonElement>($"{Base}/bookings?month={day:yyyy-MM}&zoneId={zone}");
        var inCalendar = Assert.Single(month.EnumerateArray());
        Assert.Equal("confirmed", inCalendar.GetProperty("status").GetString());

        // Cancelar desde el calendario con el motivo, y deshacer.
        var noReason = await admin.PostAsJsonAsync($"{Base}/bookings/{id}/cancel", new { reason = "" });
        Assert.Contains("Escribe el motivo. Lo ve el residente.", await noReason.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{Base}/bookings/{id}/cancel", new { reason = "evento del conjunto" })).StatusCode);
        Assert.Equal("Cancelada por la administración: Evento del conjunto", (await Mine(owner, id)).GetProperty("reason").GetString());
        Assert.Empty((await admin.GetFromJsonAsync<JsonElement>($"{Base}/bookings?month={day:yyyy-MM}&zoneId={zone}")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/bookings/{id}/undo", null)).StatusCode);
        Assert.Equal("confirmed", (await Mine(owner, id)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task La_pendiente_sin_respuesta_se_cancela_sola_24_horas_antes()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var zone = await ApprovalZone(admin);
        // Mañana a las 0:00 empieza en menos de 24 horas: ya no se puede aprobar.
        var late = await Request(owner, zone, Today.AddDays(1), 0);
        Assert.DoesNotContain((await admin.GetFromJsonAsync<JsonElement>($"{Base}/bookings/pending")).EnumerateArray(), b => b.GetProperty("id").GetString() == late);
        var approve = await admin.PostAsync($"{Base}/bookings/{late}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, approve.StatusCode);
        Assert.Contains("ya no está por aprobar", await approve.Content.ReadAsStringAsync());
        var expired = await Mine(owner, late);
        Assert.Equal("cancelled", expired.GetProperty("status").GetString());
        Assert.Equal("Se canceló sola: la administración no respondió a tiempo", expired.GetProperty("reason").GetString());

        // El worker hace lo mismo con las que nadie tocó. Mañana a las 0:00 (el bloque quedó libre al cancelarse la
        // anterior) siempre está a menos de 24 horas; a la 1:00 no lo está si la prueba corre entre las 0:00 y la 1:00.
        var other = await Request(owner, zone, Today.AddDays(1), 0);
        using var scope = factory.Services.CreateScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CancelUnansweredBookingsCommand()) >= 1);
        Assert.Equal("cancelled", (await Mine(owner, other)).GetProperty("status").GetString());
        // Una pendiente lejana sigue esperando.
        var far = await Request(owner, zone, Today.AddDays(5), 9);
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CancelUnansweredBookingsCommand());
        Assert.Equal("pending", (await Mine(owner, far)).GetProperty("status").GetString());
    }
}
