using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Bookings;
using Rexi.Application.Finance;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential.Residents;
using Rexi.Application.Rules;
using Rexi.Application.Visitors;
using Rexi.Domain.Bookings;
using Rexi.Domain.Finance;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Avisos de PQRS, reservas, visitas, residentes, mora y cuotas en la bandeja (centro-notificaciones 3.2 y 3.3).</summary>
[Collection(ApiCollection.Name)]
public class ModuleNotificationsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<IReadOnlyList<(string Title, string Body, string? Link)>> Inbox(HttpClient c) =>
        (await c.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications?pageSize=100")).GetProperty("items").EnumerateArray()
            .Select(n => (n.GetProperty("title").GetString()!, n.GetProperty("body").GetString()!, n.GetProperty("link").GetString())).ToList();

    [Fact]
    public async Task Cada_modulo_deja_su_aviso_a_quien_corresponde_y_sin_montos()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var started = DateTimeOffset.UtcNow.AddSeconds(-1);
        try
        {
            using var scope = factory.Services.CreateScope();
            var sp = scope.ServiceProvider;
            var db = sp.GetRequiredService<RexiDbContext>();
            var me = await db.Residents.AsNoTracking().FirstAsync(r => r.Email == "propietario@ejemplo.test");
            var rented = await db.Residents.AsNoTracking().FirstAsync(r => r.Email == "arrendatario@ejemplo.test");
            var date = new DateOnly(2027, 3, 12);

            var pqrs = new PqrsCase { ComplexId = me.ComplexId, Year = 2027, Sequence = 7, UnitId = me.UnitId, AuthorResidentId = me.Id, AuthorUserId = me.UserId!.Value, AuthorName = "x", Text = "x", CreatedAt = started, DeadlineFrom = started };
            var pqrsNotifier = sp.GetRequiredService<IPqrsNotifier>();
            await pqrsNotifier.ArrivedAsync(pqrs, default);
            await pqrsNotifier.ArrivedAsync(pqrs, default); // El mismo hecho no se repite.
            await pqrsNotifier.UpdatedAsync(pqrs, new PqrsEvent { CaseId = pqrs.Id, Kind = PqrsEventKind.Answer, By = "Ana", At = started }, default);

            var booking = new Booking { ComplexId = me.ComplexId, ZoneId = Guid.NewGuid(), UnitId = me.UnitId, BookedByUserId = me.UserId!.Value, BookedByName = "x", Date = date, Hour = 8, EndHour = 10, Status = BookingStatus.Confirmed, CreatedAt = started };
            var bookingNotifier = sp.GetRequiredService<IBookingNotifier>();
            await bookingNotifier.RequestedAsync(booking, "Piscina", default);
            await bookingNotifier.DecidedAsync(booking, "Piscina", default);

            await sp.GetRequiredService<IVisitNotifier>().OverdueAsync(new Visit { ComplexId = me.ComplexId, UnitId = me.UnitId, ResidentUserId = me.UserId!.Value }, default);

            var residents = sp.GetRequiredService<IResidentNotifier>();
            await residents.TenantRetiredAsync(rented, default);
            await residents.TenantRevokedAsync(rented, default);

            await sp.GetRequiredService<IArrearsNotifier>().BlockNoticeAsync(me.ComplexId, me.UnitId, ["Reservar zonas comunes"], date, default);
            await sp.GetRequiredService<IReceiptSender>().SendAsync(new Fee { ComplexId = me.ComplexId, UnitId = me.UnitId, Period = "2027-03" }, default);

            var forAdmin = await Inbox(admin);
            Assert.Single(forAdmin, n => n.Body.Contains("PQRS-2027-007"));
            Assert.Contains(forAdmin, n => n.Title == "Hay una reserva por aprobar" && n.Link == "/administradora/reservas");
            Assert.Contains(forAdmin, n => n.Title == "Retiraron un arrendatario");

            var forOwner = await Inbox(owner);
            Assert.Contains(forOwner, n => n.Title == "Respondieron tu PQRS" && n.Link == "/residente/pqrs");
            Assert.Contains(forOwner, n => n.Title == "Aprobaron tu reserva" && n.Body.StartsWith("Piscina"));
            Assert.Contains(forOwner, n => n.Title == "Tu visita sigue adentro");
            Assert.Contains(forOwner, n => n.Title == "Cerraron el acceso de tu arrendatario");
            Assert.Contains(forOwner, n => n.Title == "Aviso de restricciones en tu unidad" && n.Body.Contains("Reservar zonas comunes"));
            Assert.Contains(forOwner, n => n.Title == "Ya está tu recibo" && n.Body.Contains("marzo de 2027") && !n.Body.Contains('$'));

            // Aislamiento: portería no recibe nada de esto y el arrendatario no ve las respuestas al propietario.
            Assert.DoesNotContain(await Inbox(guard), n => n.Body.Contains("PQRS-2027-007") || n.Body.StartsWith("Piscina, 12"));
            Assert.DoesNotContain(await Inbox(tenant), n => n.Body.Contains("PQRS-2027-007") || n.Body.StartsWith("Piscina, 12"));
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM notifications.notification_deliveries WHERE at >= {started}");
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM notifications.notifications WHERE created_at >= {started}");
        }
    }
}
