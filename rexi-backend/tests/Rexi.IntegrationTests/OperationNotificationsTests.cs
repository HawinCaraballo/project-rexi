using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Finance;
using Rexi.Application.Fines;
using Rexi.Application.Maintenance;
using Rexi.Application.Residential.Residents;
using Rexi.Application.Surveys;
using Rexi.Domain.Announcements;
using Rexi.Domain.Finance;
using Rexi.Domain.Fines;
using Rexi.Domain.Maintenance;
using Rexi.Domain.Residential;
using Rexi.Domain.Surveys;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Avisos de vehículos, portería, pagos, multas, encuestas y mantenimiento en la bandeja de quien corresponde.</summary>
[Collection(ApiCollection.Name)]
public class OperationNotificationsTests(RexiApiFactory factory)
{
    private const string Complex = "/api/v1/complexes";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var s = await Ok(await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password }));
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<JsonElement> Ok(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"{res.StatusCode}: {body}");
        return body.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(body);
    }

    private sealed record Notice(string Type, string Title, string Body, string? Link);

    /// <summary>Lo que le llegó a esa persona desde <c>since</c>.</summary>
    private static async Task<List<Notice>> Inbox(HttpClient c, DateTimeOffset since) =>
        (await Ok(await c.GetAsync("/api/v1/me/notifications?pageSize=100"))).GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("createdAt").GetDateTimeOffset() >= since)
            .Select(n => new Notice(n.GetProperty("type").GetString()!, n.GetProperty("title").GetString()!, n.GetProperty("body").GetString()!, n.GetProperty("link").GetString())).ToList();

    private static async Task<string> UnitId(HttpClient guard) => (await Ok(await guard.GetAsync("/api/v1/gate/search?q=A-103"))).GetProperty("unitId").GetString()!;

    [Fact]
    public async Task Porteria_avisa_la_visita_al_residente_y_la_urgencia_a_la_administracion()
    {
        var (admin, owner, guard) = (await As("admin@ejemplo.test"), await As("propietario@ejemplo.test"), await As("porteria@ejemplo.test"));
        var tenant = await As("arrendatario@ejemplo.test");
        var since = DateTimeOffset.UtcNow.AddSeconds(-1);
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));
        var visit = await Ok(await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "oneTime", visitorName = "Nombre Reservado", date = now.ToString("yyyy-MM-dd"), time = now.ToString("HH:mm"), durationHours = 2 }));
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "visit", id = visit.GetProperty("id").GetString() }));

        var arrived = Assert.Single(await Inbox(owner, since), n => n.Type == "visitArrived");
        Assert.Equal("/residente/visitantes", arrived.Link);
        Assert.StartsWith("Portería registró su entrada a las ", arrived.Body);
        Assert.DoesNotContain("Nombre Reservado", arrived.Title + arrived.Body);
        Assert.DoesNotContain(await Inbox(tenant, since), n => n.Type == "visitArrived");

        // Por llamada pudo autorizarla cualquiera de la unidad: les llega a todos.
        var unitId = await UnitId(guard);
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/quick-visits", new { unitId, visitorName = "Por Llamada", durationHours = 2 }));
        Assert.Single(await Inbox(tenant, since), n => n.Type == "visitArrived");

        // Urgencia: sin el motivo, que puede ser de salud.
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/emergencies", new { unitId, name = "Paramédico", reason = "Salud" }));
        // Lo registrado sin conexión avisa al llegar, y repetir el envío no lo repite.
        var offline = new { localId = Guid.NewGuid(), kind = "emergency", at = DateTimeOffset.UtcNow.AddMinutes(-30), unitId, note = "Policía" };
        for (var i = 0; i < 2; i++) await Ok(await guard.PostAsJsonAsync("/api/v1/gate/offline-events", new { sentAt = DateTimeOffset.UtcNow, events = new[] { offline } }));
        var urgent = (await Inbox(admin, since)).Where(n => n.Title == "Entrada por urgencia").ToList();
        Assert.Equal(2, urgent.Count);
        Assert.All(urgent, n => Assert.DoesNotContain("Salud", n.Title + n.Body));
        Assert.DoesNotContain(await Inbox(guard, since), n => n.Type is "gateAlert" or "visitArrived");
    }

    [Fact]
    public async Task El_vehiculo_avisa_a_la_administracion_y_la_decision_al_residente()
    {
        var (admin, owner, guard) = (await As("admin@ejemplo.test"), await As("propietario@ejemplo.test"), await As("porteria@ejemplo.test"));
        var since = DateTimeOffset.UtcNow.AddSeconds(-1);
        var file = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xE0]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        var car = await Ok(await owner.PostAsync("/api/v1/me/vehicles", new MultipartFormDataContent
        {
            { new StringContent("car"), "type" }, { new StringContent("AVS731"), "plate" }, { new StringContent("Mazda"), "brand" },
            { new StringContent("Rojo"), "color" }, { new StringContent("false"), "otherFormat" }, { file, "card", "tarjeta.jpg" },
        }));
        var id = car.GetProperty("id").GetString();
        var submitted = Assert.Single(await Inbox(admin, since), n => n.Type == "vehicleSubmitted");
        Assert.DoesNotContain("AVS731", submitted.Body);

        // Entra a portería mientras está por aprobar.
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "vehicle", id }));
        Assert.Contains(await Inbox(admin, since), n => n.Title == "Entró un vehículo sin aprobar");

        var url = $"{Complex}/{DevSeeder.DemoComplexId}/vehicles/{id}";
        await Ok(await admin.PostAsJsonAsync($"{url}/reject", new { reason = "La placa no coincide con la tarjeta" }));
        await Ok(await admin.PostAsync($"{url}/undo", null));
        await Ok(await admin.PostAsync($"{url}/approve", null));
        await Ok(await admin.PostAsync($"{url}/deactivate", null));
        var mine = (await Inbox(owner, since)).Where(n => n.Type == "vehicleReviewed").ToList();
        Assert.Contains(mine, n => n.Title == "Rechazaron tu vehículo" && n.Body.Contains("La placa no coincide con la tarjeta"));
        Assert.Contains(mine, n => n.Title == "Aprobaron tu vehículo" && n.Link == "/residente/vehiculos");
        Assert.Contains(mine, n => n.Title == "Dieron de baja tu vehículo");
        Assert.Equal(3, mine.Count);
    }

    [Fact]
    public async Task Los_pagos_avisan_a_la_unidad_sin_montos()
    {
        var (admin, owner) = (await As("admin@ejemplo.test"), await As("propietario@ejemplo.test"));
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var me = await sp.GetRequiredService<RexiDbContext>().Residents.AsNoTracking().FirstAsync(r => r.Email == "propietario@ejemplo.test");
        var since = DateTimeOffset.UtcNow.AddSeconds(-1);

        var url = $"{Complex}/{me.ComplexId}/accounts/{me.UnitId}";
        var due = (await Ok(await admin.GetAsync(url))).GetProperty("account").GetProperty("balanceDue").GetDecimal();
        var paid = await Ok(await admin.PostAsJsonAsync($"{url}/payments", new { amount = due + 1000, paidOn = "2026-12-09", method = "cash", reference = "AVISO-1" }));
        var row = paid.GetProperty("account").GetProperty("payments").EnumerateArray().Single(p => p.GetProperty("reference").GetString() == "AVISO-1");
        var pid = row.GetProperty("id").GetString();
        await Ok(await admin.PostAsync($"{url}/payments/{pid}/receipt/resend", null));
        await Ok(await admin.PostAsJsonAsync($"{url}/payments/{pid}/void", new { reason = "Registrado dos veces." }));

        var payment = new Payment { ComplexId = me.ComplexId, UnitId = me.UnitId, Amount = 1, PaidOn = new DateOnly(2026, 12, 9), ReportedByName = "x", RejectionReason = "No se ve el valor" };
        await sp.GetRequiredService<IPaymentNotifier>().RejectedAsync(payment, default);

        var mine = (await Inbox(owner, since)).Where(n => n.Type == "paymentUpdated").ToList();
        Assert.Contains(mine, n => n.Title == "Tu pago quedó aplicado" && n.Body.Contains(row.GetProperty("receiptCode").GetString()!));
        Assert.Contains(mine, n => n.Title == "Te reenviaron un recibo");
        Assert.Contains(mine, n => n.Title == "Anularon un pago de tu unidad" && n.Body.StartsWith("Motivo: Registrado dos veces. "));
        Assert.Contains(mine, n => n.Title == "Rechazaron tu comprobante" && n.Body.StartsWith("Motivo: No se ve el valor. "));
        Assert.All(mine, n => Assert.DoesNotContain("$", n.Body));
        Assert.DoesNotContain(await Inbox(admin, since), n => n.Type == "paymentUpdated");
    }

    [Fact]
    public async Task Multas_encuestas_mantenimiento_e_invitaciones_llegan_a_quien_corresponde()
    {
        var (admin, owner, guard) = (await As("admin@ejemplo.test"), await As("propietario@ejemplo.test"), await As("porteria@ejemplo.test"));
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<RexiDbContext>();
        var me = await db.Residents.AsNoTracking().FirstAsync(r => r.Email == "propietario@ejemplo.test");
        var managerId = await db.ComplexManagers.AsNoTracking().Where(m => m.ComplexId == me.ComplexId).Select(m => m.UserId).FirstAsync();
        var now = DateTimeOffset.UtcNow;
        var since = now.AddSeconds(-1);

        var fines = sp.GetRequiredService<IFineNotifier>();
        var fine = new Fine { ComplexId = me.ComplexId, UnitId = me.UnitId, Offense = "Ruido", Description = "Dato de terceros", ProposedByName = "x" };
        await fines.ProposedAsync(fine, default);
        fine.Approve(150000, "Ana", now);
        await fines.ApprovedAsync(fine, default);
        fine.Appeal("No fui yo", null, "x", now);
        await fines.AppealedAsync(fine, default);
        fine.ResolveAppeal(true, "Se comprobó el error", "Ana", now);
        await fines.AppealResolvedAsync(fine, true, default);

        var surveys = sp.GetRequiredService<ISurveyNotifier>();
        var survey = new Survey { ComplexId = me.ComplexId, Question = "¿Pintamos la fachada de avisos?", Audience = AudienceKind.Complex, ClosesAt = now };
        await surveys.PublishedAsync(survey, default);
        await surveys.ClosedAsync(survey, default);
        // Otra torre: no es para este residente.
        await surveys.PublishedAsync(new Survey { ComplexId = me.ComplexId, Question = "Otra torre", Audience = AudienceKind.Towers, TowerIds = [Guid.NewGuid()], ClosesAt = now }, default);

        var maintenance = sp.GetRequiredService<IMaintenanceNotifier>();
        var ticket = new Ticket { ComplexId = me.ComplexId, Number = 9001, Area = "Ascensor", Description = "x", RequestedByUserId = me.UserId, RequestedByName = "x" };
        await maintenance.CreatedAsync(ticket, default);
        await maintenance.ResolvedAsync(ticket, default);
        var own = new Ticket { ComplexId = me.ComplexId, Number = 9002, Area = "Portón", Description = "x", RequestedByUserId = managerId, RequestedByName = "x" };
        await maintenance.CreatedAsync(own, default);
        await maintenance.ResolvedAsync(own, default);

        var residents = sp.GetRequiredService<IResidentNotifier>();
        await residents.InvitationRenewedAsync(me, default);
        for (var i = 0; i < 2; i++) await residents.DataReportedAsync(me, default);

        var forOwner = await Inbox(owner, since);
        Assert.Contains(forOwner, n => n.Title == "Tu unidad tiene una multa" && n.Body.StartsWith("Puedes apelar hasta el ") && !n.Body.Contains("150"));
        Assert.Contains(forOwner, n => n.Title == "Aceptaron tu apelación" && n.Body.EndsWith("Se comprobó el error"));
        Assert.Equal(2, forOwner.Count(n => n.Type == "survey" && n.Body == survey.Question));
        Assert.DoesNotContain(forOwner, n => n.Body == "Otra torre");
        Assert.Single(forOwner, n => n.Type == "maintenanceResolved" && n.Body.StartsWith("MT-9001"));

        var forAdmin = await Inbox(admin, since);
        Assert.Equal(["Apelaron una multa", "Hay una multa por aprobar"], forAdmin.Where(n => n.Type == "fineReceived").Select(n => n.Title).Order());
        Assert.Contains(forAdmin, n => n.Type == "maintenanceReceived" && n.Body == "MT-9001: Ascensor");
        Assert.Single(forAdmin, n => n.Title == "Un residente dice que sus datos están mal");
        Assert.Contains(forAdmin, n => n.Title == "Un residente pidió otro enlace");
        Assert.DoesNotContain(forAdmin, n => n.Type == "maintenanceResolved");
        Assert.Empty(await Inbox(guard, since));
    }

    [Fact]
    public async Task Cada_rol_solo_ve_en_preferencias_los_avisos_que_le_llegan()
    {
        async Task<List<string>> Types(string email) =>
            (await Ok(await (await As(email)).GetAsync("/api/v1/me/notification-preferences"))).EnumerateArray().Select(p => p.GetProperty("type").GetString()!).ToList();
        string[] admin = ["vehicleSubmitted", "gateAlert", "fineReceived", "maintenanceReceived"];
        string[] resident = ["vehicleReviewed", "visitArrived", "paymentUpdated", "fineUpdated", "survey", "maintenanceResolved"];
        var forAdmin = await Types("admin@ejemplo.test");
        Assert.All(admin, t => Assert.Contains(t, forAdmin));
        Assert.Empty(forAdmin.Intersect(resident));
        var forResident = await Types("propietario@ejemplo.test");
        Assert.All(resident, t => Assert.Contains(t, forResident));
        Assert.Empty(forResident.Intersect(admin));
        Assert.Empty((await Types("porteria@ejemplo.test")).Intersect([.. admin, .. resident]));
    }
}
