using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Vehicles;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Portería sin conexión (E09 › CU-1.09.11 y .12).</summary>
[Collection(ApiCollection.Name)]
public class GateOfflineEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Reviews = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/gate-reviews";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var s = await Ok(await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password }));
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<JsonElement> Ok(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(expected == res.StatusCode, $"{res.StatusCode}: {body}");
        return body.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static async Task<JsonElement> Visit(HttpClient owner, string name, string? plate = null)
    {
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));
        return await Ok(await owner.PostAsJsonAsync("/api/v1/me/visits",
            new { kind = "oneTime", visitorName = name, plate, date = now.ToString("yyyy-MM-dd"), time = now.ToString("HH:mm"), durationHours = 4 }));
    }

    private static string Id(JsonElement e) => e.GetProperty("id").GetString()!;

    private static async Task<JsonElement> Sync(HttpClient guard, params object[] events) =>
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/offline-events", new { sentAt = DateTimeOffset.UtcNow, events }));

    private static async Task<List<JsonElement>> Log(HttpClient guard, string who) =>
        (await Ok(await guard.GetAsync("/api/v1/gate/log"))).EnumerateArray().Where(e => e.GetProperty("who").GetString()!.StartsWith(who)).ToList();

    private static async Task<List<JsonElement>> Pending(HttpClient admin, string who) =>
        (await Ok(await admin.GetAsync(Reviews))).EnumerateArray().Where(e => e.GetProperty("who").GetString()!.StartsWith(who)).ToList();

    [Fact]
    public async Task La_lista_descargada_lleva_solo_lo_autorizado_y_lo_minimo()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/v1/gate/offline-list")).StatusCode);
        var visit = await Visit(owner, "Lista Vigente");
        var cancelled = await Visit(owner, "Lista Cancelada");
        await owner.PostAsync($"/api/v1/me/visits/{Id(cancelled)}/cancel", null);
        var unitId = Guid.Parse((await Ok(await guard.GetAsync("/api/v1/gate/search?q=A-103"))).GetProperty("unitId").GetString()!);
        Guid approved;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            Vehicle Car(string plate, VehicleStatus status) => new() { ComplexId = DevSeeder.DemoComplexId, UnitId = unitId, Plate = plate, Brand = "Marca", Color = "Gris", Status = status };
            var ok = Car("LDA101", VehicleStatus.Approved);
            db.Vehicles.AddRange(ok, Car("LDA102", VehicleStatus.PendingApproval), Car("LDA103", VehicleStatus.Deactivated));
            await db.SaveChangesAsync();
            approved = ok.Id;
        }
        await Sync(guard, new { localId = Guid.NewGuid(), kind = "vehicleEntry", at = DateTimeOffset.UtcNow, refId = approved, plate = "LDA101" });

        var res = await guard.GetAsync("/api/v1/gate/offline-list");
        Assert.True(res.Headers.CacheControl?.NoStore);
        var list = await Ok(res);
        Assert.Equal(TimeSpan.FromHours(12), list.GetProperty("expiresAt").GetDateTimeOffset() - list.GetProperty("downloadedAt").GetDateTimeOffset());
        var mine = list.GetProperty("visits").EnumerateArray().Single(v => Id(v) == Id(visit));
        Assert.Equal(visit.GetProperty("shortCode").GetString(), mine.GetProperty("code").GetString());
        Assert.Single(mine.GetProperty("windows").EnumerateArray());
        Assert.DoesNotContain(list.GetProperty("visits").EnumerateArray(), v => Id(v) == Id(cancelled));
        // Ni documentos, ni teléfonos, ni el valor del QR, ni mora: solo estos campos salen al equipo.
        Assert.Equal(["code", "enteredAt", "id", "name", "plate", "unitId", "windows"], mine.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(["downloadedAt", "expiresAt", "units", "vehicles", "visits"], list.EnumerateObject().Select(p => p.Name).Order());
        // Solo la aprobada, y dice que está adentro.
        var cars = list.GetProperty("vehicles").EnumerateArray().ToList();
        Assert.DoesNotContain(cars, c => c.GetProperty("plate").GetString() is "LDA102" or "LDA103");
        var car = cars.Single(c => Id(c) == approved.ToString());
        Assert.True(car.GetProperty("inside").GetBoolean());
        Assert.Equal(["id", "inside", "plate", "unitId"], car.EnumerateObject().Select(p => p.Name).Order());
    }

    [Fact]
    public async Task Lo_registrado_sin_conexion_sube_con_su_hora_y_no_se_duplica()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var visit = await Visit(owner, "Subida Simple", "SBD123");
        var (entry, exit) = (Guid.NewGuid(), Guid.NewGuid());
        var at = DateTimeOffset.UtcNow;
        object[] events =
        [
            // Llegan en desorden: se guardan en el orden en que pasaron.
            new { localId = exit, kind = "visitExit", at = at.AddSeconds(2), refId = Id(visit) },
            new { localId = entry, kind = "visitEntry", at, refId = Id(visit) },
        ];
        for (var i = 0; i < 2; i++)
        {
            var r = await Sync(guard, events);
            Assert.Equal(2, r.GetProperty("localIds").GetArrayLength());
            Assert.Equal(0, r.GetProperty("review").GetInt32());
        }
        var log = await Log(guard, "Subida Simple");
        Assert.Equal(["exit", "entry"], log.Select(e => e.GetProperty("kind").GetString()));
        Assert.All(log, e => Assert.True(e.GetProperty("offline").GetBoolean()));
        Assert.True((log[1].GetProperty("at").GetDateTimeOffset() - at).Duration() < TimeSpan.FromMilliseconds(1));
        Assert.False((await Ok(await guard.GetAsync($"/api/v1/gate/visits/{Id(visit)}"))).GetProperty("inside").GetBoolean());
    }

    [Fact]
    public async Task Si_la_respuesta_se_perdio_el_registro_no_se_repite()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var visit = await Visit(owner, "Respuesta Perdida");
        var localId = Guid.NewGuid();
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/entries", new { type = "visit", id = Id(visit), localId }));
        // El equipo no supo que quedó y lo sube otra vez.
        var r = await Sync(guard, new { localId, kind = "visitEntry", at = DateTimeOffset.UtcNow, refId = Id(visit) });
        Assert.Equal(0, r.GetProperty("review").GetInt32());
        Assert.False(Assert.Single(await Log(guard, "Respuesta Perdida")).GetProperty("offline").GetBoolean());
    }

    [Fact]
    public async Task Lo_que_choca_queda_en_la_bitacora_y_para_revision()
    {
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var visit = await Visit(owner, "Choque Cancelado");
        await owner.PostAsync($"/api/v1/me/visits/{Id(visit)}/cancel", null);
        await Task.Delay(20);

        var r = await Sync(guard, new { localId = Guid.NewGuid(), kind = "visitEntry", at = DateTimeOffset.UtcNow, refId = Id(visit) });
        Assert.Equal(1, r.GetProperty("review").GetInt32());
        // Entró de verdad: sigue adentro para poder registrar su salida.
        Assert.Contains((await Ok(await guard.GetAsync("/api/v1/gate/inside"))).EnumerateArray(), x => Id(x) == Id(visit));

        var pending = Assert.Single(await Pending(admin, "Choque Cancelado"));
        Assert.Equal("El residente había cancelado la visita", pending.GetProperty("review").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.PostAsync($"{Reviews}/{Id(pending)}/reviewed", null)).StatusCode);
        for (var i = 0; i < 2; i++) await Ok(await admin.PostAsync($"{Reviews}/{Id(pending)}/reviewed", null), HttpStatusCode.NoContent);
        Assert.Empty(await Pending(admin, "Choque Cancelado"));
        var log = Assert.Single(await Log(guard, "Choque Cancelado"));
        Assert.True(log.GetProperty("reviewed").GetBoolean());
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/exits", new { type = "visit", id = Id(visit) }));
    }

    [Fact]
    public async Task Registro_rapido_residente_negada_y_urgencia_sin_conexion()
    {
        var guard = await As("porteria@ejemplo.test");
        var unitId = (await Ok(await guard.GetAsync("/api/v1/gate/search?q=A-103"))).GetProperty("unitId").GetString();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var quick = Guid.NewGuid();
        var at = DateTimeOffset.UtcNow.AddSeconds(-5);
        await Sync(guard,
            new { localId = quick, kind = "quick", at, unitId, name = $"{tag} rápida", plate = "xyz 987", durationHours = 2 },
            // La salida señala la entrada que tampoco había subido.
            new { localId = Guid.NewGuid(), kind = "visitExit", at = at.AddSeconds(1), refId = quick },
            new { localId = Guid.NewGuid(), kind = "resident", at = at.AddSeconds(2), unitId, name = $"{tag} residente" },
            new { localId = Guid.NewGuid(), kind = "denied", at = at.AddSeconds(3), unitId, name = $"{tag} negada", note = "La unidad no autorizó o no contestó" },
            new { localId = Guid.NewGuid(), kind = "emergency", at = at.AddSeconds(4), unitId, name = $"{tag} urgencia", note = "Salud" });
        var log = await Log(guard, tag);
        Assert.Equal(["emergency", "denied", "resident", "exit", "entry"], log.Select(e => e.GetProperty("kind").GetString()));
        Assert.Equal($"{tag} urgencia | Salud", log[0].GetProperty("who").GetString());
        Assert.All(log, e => Assert.Equal("A-103", e.GetProperty("unit").GetString()));
        Assert.All(log, e => Assert.Equal(JsonValueKind.Null, e.GetProperty("review").ValueKind));
        Assert.DoesNotContain((await Ok(await guard.GetAsync("/api/v1/gate/inside"))).EnumerateArray(), x => x.GetProperty("name").GetString() == $"{tag} rápida");
    }

    [Fact]
    public async Task Corrige_el_reloj_del_equipo_y_no_acepta_otro_autor()
    {
        var guard = await As("porteria@ejemplo.test");
        var tag = Guid.NewGuid().ToString("N")[..8];
        // El reloj del equipo va dos horas adelantado; quien registró no es del conjunto.
        var device = DateTimeOffset.UtcNow.AddHours(2);
        var stranger = Guid.NewGuid();
        await Ok(await guard.PostAsJsonAsync("/api/v1/gate/offline-events", new
        {
            sentAt = device, events = new[] { new { localId = Guid.NewGuid(), kind = "denied", at = device.AddSeconds(-30), guardId = stranger, name = tag } },
        }));
        var e = Assert.Single(await Log(guard, tag));
        Assert.InRange((DateTimeOffset.UtcNow - e.GetProperty("at").GetDateTimeOffset()).TotalSeconds, 25, 60);
        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<RexiDbContext>().GateEvents.AsNoTracking().SingleAsync(x => x.Id == Guid.Parse(Id(e)));
        Assert.NotEqual(stranger, saved.GuardUserId);
        Assert.Equal(saved.SyncedBy, saved.GuardUserId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await guard.PostAsJsonAsync("/api/v1/gate/offline-events", new { sentAt = device, events = Array.Empty<object>() })).StatusCode);
    }
}
