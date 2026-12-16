using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Bookings;
using Rexi.Domain.Residential;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class MyHomeEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Residents = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/residents";
    private static string Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5)).ToString("yyyy-MM-dd");
    private static string Dia(int dias) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5)).AddDays(dias).ToString("yyyy-MM-dd");

    private async Task<HttpClient> As(string email, string? password = null)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = password ?? RexiApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private void SetToken(string email, string token)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        foreach (var r in db.Residents.Where(r => r.Email == email && r.Account == ResidentAccount.Invited).ToList())
            r.InviteTokenHash = ResidentRules.Hash(token);
        db.SaveChanges();
    }

    /// <summary>Propietario nuevo con cuenta activa en una unidad, para no tocar a los del seed.</summary>
    private async Task<HttpClient> NewOwner(string name, string email, string unit, bool livesInUnit = true)
    {
        var admin = await As("admin@ejemplo.test");
        var id = (await admin.GetFromJsonAsync<JsonElement>($"{Residents}/units")).EnumerateArray()
            .First(u => u.GetProperty("label").GetString() == unit).GetProperty("id").GetString();
        var res = await admin.PostAsJsonAsync(Residents, new { name, document = $"CC {Random.Shared.Next(10000000, 99999999)}", phone = "300 000 0000", email, unitIds = new[] { id }, livesInUnit });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var token = $"hogar-{Guid.NewGuid():N}";
        SetToken(email, token);
        var anon = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anon.PostAsJsonAsync($"/api/v1/invitations/{token}/activate", new { acceptsData = true, password = "clave-de-prueba" })).StatusCode);
        return await As(email, "clave-de-prueba");
    }

    [Fact]
    public async Task Nucleo_familiar_y_arrendatario_del_seed()
    {
        var alejandro = await As("propietario@ejemplo.test");
        var home = await alejandro.GetFromJsonAsync<JsonElement>("/api/v1/me/home");
        Assert.Equal("A-103", home.GetProperty("unit").GetString());
        Assert.Equal("owner", home.GetProperty("relation").GetString());
        Assert.Equal("Laura Méndez Ortiz", home.GetProperty("tenant").GetProperty("name").GetString());
        Assert.True(home.GetProperty("tenant").GetProperty("activated").GetBoolean());
        Assert.Equal(["vehicle", "family"], home.GetProperty("steps").EnumerateArray().Select(s => s.GetProperty("step").GetString()!).ToArray());
        var unitId = home.GetProperty("unitId").GetString();
        var url = $"/api/v1/me/home/{unitId}";

        // Núcleo familiar: campos obligatorios, autorización y sin documentos repetidos.
        var vacio = await alejandro.PostAsJsonAsync($"{url}/family", new { name = "", document = "", authorized = false });
        var errores = (await vacio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Escribe el nombre completo", errores.GetProperty("name")[0].GetString());
        Assert.Equal("Escribe el documento", errores.GetProperty("document")[0].GetString());
        Assert.Equal("Confirma que tienes su autorización", errores.GetProperty("authorized")[0].GetString());
        var doc = $"TI {Random.Shared.Next(10000000, 99999999)}";
        var nuevo = await (await alejandro.PostAsJsonAsync($"{url}/family", new { name = "Tomás Sierra Prueba", document = doc, authorized = true })).Content.ReadFromJsonAsync<JsonElement>();
        var repetido = await alejandro.PostAsJsonAsync($"{url}/family", new { name = "Otro", document = doc.Replace(" ", ""), authorized = true });
        Assert.Equal("Esa persona ya está en tu hogar", (await repetido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("document")[0].GetString());

        // Quitar y deshacer.
        var memberId = nuevo.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await alejandro.DeleteAsync($"{url}/family/{memberId}")).StatusCode);
        Assert.DoesNotContain(doc, await alejandro.GetStringAsync("/api/v1/me/home"));
        Assert.Equal(HttpStatusCode.NoContent, (await alejandro.PostAsync($"{url}/family/{memberId}/restore", null)).StatusCode);
        Assert.Contains(doc, await alejandro.GetStringAsync("/api/v1/me/home"));

        // La ficha de la administradora muestra el núcleo familiar.
        var admin = await As("admin@ejemplo.test");
        var lauraId = (await admin.GetFromJsonAsync<JsonElement>($"{Residents}?q=Laura Méndez")).GetProperty("items")[0].GetProperty("id").GetString();
        var ficha = await admin.GetFromJsonAsync<JsonElement>($"{Residents}/{lauraId}");
        Assert.Contains(ficha.GetProperty("family").EnumerateArray(), f => f.GetProperty("document").GetString() == doc);

        // Ya hay arrendatario vigente: no invita otro. El contrato se extiende solo hacia adelante.
        var otro = await alejandro.PostAsJsonAsync($"{url}/tenant", new { name = "Nadie", document = "CC 1", email = "nadie@example.com", start = Hoy, end = Dia(300) });
        Assert.Equal(HttpStatusCode.Conflict, otro.StatusCode);
        var fin = home.GetProperty("tenant").GetProperty("contractEnd").GetString()!;
        var antes = await alejandro.PutAsJsonAsync($"{url}/tenant/contract", new { end = fin });
        Assert.StartsWith("Elige una fecha después del", (await antes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("end")[0].GetString());

        // La arrendataria ve su contrato y no invita arrendatarios.
        var laura = await As("arrendatario@ejemplo.test");
        var suyo = await laura.GetFromJsonAsync<JsonElement>("/api/v1/me/home");
        Assert.Equal("tenant", suyo.GetProperty("relation").GetString());
        Assert.Equal(fin, suyo.GetProperty("contractEnd").GetString());
        Assert.Equal(JsonValueKind.Null, suyo.GetProperty("tenant").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, (await laura.PostAsJsonAsync($"{url}/tenant", new { name = "X", document = "CC 2", email = "x@example.com", start = Hoy, end = Dia(30) })).StatusCode);
    }

    [Fact]
    public async Task Invitar_extender_y_retirar_al_arrendatario()
    {
        var owner = await NewOwner("Ramiro Propietario Arrienda", "ramiro.arrienda@example.com", "B-401", livesInUnit: false);
        var home = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/home");
        Assert.False(home.GetProperty("livesInUnit").GetBoolean());
        Assert.Equal("tenant", home.GetProperty("steps")[0].GetProperty("step").GetString());
        Assert.False(home.GetProperty("steps")[0].GetProperty("done").GetBoolean());
        var url = $"/api/v1/me/home/{home.GetProperty("unitId").GetString()}";

        // Quien no vive no agrega núcleo familiar.
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync($"{url}/family", new { name = "A", document = "CC 3", authorized = true })).StatusCode);
        // CU-1.06.12: ni vehículos ni visitantes.
        var vehiculos = await owner.GetAsync("/api/v1/me/vehicles");
        Assert.Equal(HttpStatusCode.Forbidden, vehiculos.StatusCode);
        Assert.Equal("Solo quien vive en la unidad registra vehículos", (await vehiculos.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/v1/me/visits")).StatusCode);
        var visita = await owner.PostAsJsonAsync("/api/v1/me/visits", new { kind = "oneTime", visitorName = "Visita Prueba", date = Dia(1), time = "10:00", durationHours = 4 });
        Assert.Equal(HttpStatusCode.Forbidden, visita.StatusCode);
        Assert.Equal("Solo quien vive en la unidad registra visitantes", (await visita.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());

        var vacio = await owner.PostAsJsonAsync($"{url}/tenant", new { name = "", document = "", email = "malo", start = (string?)null, end = (string?)null });
        var e = (await vacio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Revisa el correo. Le falta algo, como nombre@correo.com", e.GetProperty("email")[0].GetString());
        Assert.Equal("Elige el inicio del contrato", e.GetProperty("start")[0].GetString());
        Assert.Equal("Elige el fin del contrato", e.GetProperty("end")[0].GetString());
        var alReves = await owner.PostAsJsonAsync($"{url}/tenant", new { name = "A", document = "CC 4", email = "a@example.com", start = Dia(10), end = Dia(5) });
        Assert.Equal("El fin tiene que ser después del inicio", (await alReves.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("end")[0].GetString());
        var pasado = await owner.PostAsJsonAsync($"{url}/tenant", new { name = "A", document = "CC 4", email = "a@example.com", start = Dia(-30), end = Hoy });
        Assert.Equal("El fin tiene que ser después de hoy", (await pasado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("end")[0].GetString());

        Assert.False(await owner.GetFromJsonAsync<bool>($"{url}/tenant/has-account?email=sofia.inquilina@example.com"));
        Assert.True(await owner.GetFromJsonAsync<bool>($"{url}/tenant/has-account?email=propietario@ejemplo.test"));
        var inv = await owner.PostAsJsonAsync($"{url}/tenant", new { name = "Sofía Inquilina Prueba", document = "CC 77001122", email = "Sofia.Inquilina@example.com", start = Hoy, end = Dia(365) });
        Assert.Equal(HttpStatusCode.OK, inv.StatusCode);
        Assert.Equal("invited", (await inv.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("outcome").GetString());

        var tenant = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("tenant");
        Assert.False(tenant.GetProperty("activated").GetBoolean());
        Assert.Equal("sofia.inquilina@example.com", tenant.GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"{url}/tenant/invitation", null)).StatusCode);
        var ext = await owner.PutAsJsonAsync($"{url}/tenant/contract", new { end = Dia(400) });
        Assert.Equal(Dia(400), (await ext.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("contractEnd").GetString());

        // La arrendataria activa, registra una visita y un vehículo; al retirarla se cierra todo lo suyo.
        SetToken("sofia.inquilina@example.com", "inquilina-sofia-prueba");
        var anon = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anon.PostAsJsonAsync("/api/v1/invitations/inquilina-sofia-prueba/activate", new { acceptsData = true, password = "clave-sofia" })).StatusCode);
        var sofia = await As("sofia.inquilina@example.com", "clave-sofia");
        Assert.Equal("tenant", (await sofia.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("relation").GetString());
        Assert.Equal(HttpStatusCode.OK, (await sofia.PostAsJsonAsync($"{url}/family", new { name = "Hijo de Sofía", document = "TI 55001122", authorized = true })).StatusCode);
        Guid sofiaId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var row = await db.Residents.FirstAsync(r => r.Email == "sofia.inquilina@example.com");
            sofiaId = row.UserId!.Value;
            var now = DateTimeOffset.UtcNow;
            db.Vehicles.Add(new Vehicle { ComplexId = row.ComplexId, UnitId = row.UnitId, ResidentUserId = sofiaId, Plate = "SOF123", Brand = "Kia", Color = "Gris", Status = VehicleStatus.Approved, CreatedAt = now, UpdatedAt = now });
            db.Visits.Add(new Visit { ComplexId = row.ComplexId, UnitId = row.UnitId, ResidentUserId = sofiaId, Kind = VisitKind.OneTime, VisitorName = "Amiga", ShortCode = "SOF001", QrToken = Guid.NewGuid().ToString("N"), StartsAt = now.AddHours(2), EndsAt = now.AddHours(6), CreatedAt = now, UpdatedAt = now });
            // Sus reservas: una confirmada y una pendiente futuras, y una que ya empezó hoy a las 0:00.
            var zone = await db.BookingZones.FirstAsync(z => z.ComplexId == row.ComplexId);
            var today = DateOnly.Parse(Hoy);
            Booking Reserva(DateOnly date, BookingStatus status, string note) => new()
            {
                ComplexId = row.ComplexId, ZoneId = zone.Id, UnitId = row.UnitId, BookedByUserId = sofiaId, BookedByName = "Sofía Inquilina Prueba",
                Date = date, Hour = 0, EndHour = 1, People = 4, Note = note, CancelHours = 2, Status = status, CreatedAt = now,
            };
            db.Bookings.AddRange(
                Reserva(today.AddDays(200), BookingStatus.Confirmed, "SOF-futura"),
                Reserva(today.AddDays(201), BookingStatus.Pending, "SOF-pendiente"),
                Reserva(today, BookingStatus.Confirmed, "SOF-empezada"));
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"{url}/tenant/retire", null)).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("tenant").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, (await sofia.GetAsync("/api/v1/me/home")).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            Assert.Equal(ResidentAccount.Retired, (await db.Residents.FirstAsync(r => r.Email == "sofia.inquilina@example.com")).Account);
            Assert.False(await db.UnitResidents.AnyAsync(u => u.UserId == sofiaId));
            Assert.Equal(VehicleStatus.Deactivated, (await db.Vehicles.FirstAsync(v => v.Plate == "SOF123")).Status);
            Assert.NotNull((await db.Visits.FirstAsync(v => v.ShortCode == "SOF001")).CancelledAt);
            Assert.NotNull((await db.HouseholdMembers.FirstAsync(m => m.Document == "TI 55001122")).RemovedAt);
            // Sus reservas futuras se cancelan con el motivo; la que ya empezó se respeta.
            var reservas = await db.Bookings.Where(b => b.BookedByUserId == sofiaId).ToDictionaryAsync(b => b.Note!);
            Assert.Equal(BookingStatus.Cancelled, reservas["SOF-futura"].Status);
            Assert.Equal(BookingStatus.Cancelled, reservas["SOF-pendiente"].Status);
            Assert.Equal("Se canceló: terminó el acceso de Sofía Inquilina Prueba", reservas["SOF-futura"].Reason);
            Assert.NotNull(reservas["SOF-pendiente"].ClosedAt);
            Assert.Equal(BookingStatus.Confirmed, reservas["SOF-empezada"].Status);
            db.Bookings.RemoveRange(reservas.Values);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task La_administradora_revoca_y_el_contrato_vencido_se_cierra()
    {
        var owner = await NewOwner("Inés Propietaria Dos", "ines.propietaria@example.com", "B-402");
        var url = $"/api/v1/me/home/{(await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("unitId").GetString()}";
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"{url}/tenant", new { name = "Julio Revocado Prueba", document = "CC 77003344", email = "julio.revocado@example.com", start = Hoy, end = Dia(200) })).StatusCode);

        var admin = await As("admin@ejemplo.test");
        var julio = (await admin.GetFromJsonAsync<JsonElement>($"{Residents}?q=Julio Revocado")).GetProperty("items")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Residents}/{julio}/revoke", null)).StatusCode);
        Assert.Equal("retired", (await admin.GetFromJsonAsync<JsonElement>($"{Residents}/{julio}")).GetProperty("account").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Residents}/{julio}/revoke", null)).StatusCode);

        // Otro arrendatario cuyo contrato terminó hace 4 días: pasados los 3 de gracia, la tarea diaria cierra su acceso.
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"{url}/tenant", new { name = "Karen Vencida Prueba", document = "CC 77005566", email = "karen.vencida@example.com", start = Hoy, end = Dia(200) })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync($"{url}/tenant", new { name = "X", document = "CC 9", email = "x9@example.com", start = Hoy, end = Dia(200) })).StatusCode);
        // A 5 días del fin se avisa una sola vez por fecha.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var karen = await db.Residents.FirstAsync(r => r.Email == "karen.vencida@example.com");
            karen.ContractEnd = DateOnly.Parse(Dia(5));
            await db.SaveChangesAsync();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReviewTenantContractsCommand());
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            Assert.Equal(DateOnly.Parse(Dia(5)), (await db.Residents.FirstAsync(r => r.Email == "karen.vencida@example.com")).ContractNoticeFor);
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            var karen = await db.Residents.FirstAsync(r => r.Email == "karen.vencida@example.com");
            karen.ContractEnd = DateOnly.Parse(Dia(-4));
            await db.SaveChangesAsync();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReviewTenantContractsCommand());
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            Assert.Equal(ResidentAccount.Retired, (await db.Residents.FirstAsync(r => r.Email == "karen.vencida@example.com")).Account);
        }
    }
}

[Collection(ApiCollection.Name)]
public class OwnerChangeEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Residents = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/residents";

    private async Task<HttpClient> As(string email, string? password = null)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = password ?? RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    [Fact]
    public async Task Cambiar_el_propietario_cierra_al_vendedor_e_invita_al_comprador()
    {
        var admin = await As("admin@ejemplo.test");
        var units = (await admin.GetFromJsonAsync<JsonElement>($"{Residents}/units")).EnumerateArray().ToList();
        string Id(string label) => units.First(u => u.GetProperty("label").GetString() == label).GetProperty("id").GetString()!;
        // Vendedor con dos unidades: conserva la otra.
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(Residents, new { name = "Vicente Vendedor Prueba", document = "CC 66001100", phone = "300", email = "vicente.vende@example.com", unitIds = new[] { Id("B-403"), Id("B-404") } })).StatusCode);
        var url = $"{Residents}/units/{Id("B-403")}/owner-change";

        var info = await admin.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Vicente Vendedor Prueba", info.GetProperty("sellerName").GetString());
        Assert.Equal(["B-404"], info.GetProperty("sellerOtherUnits").EnumerateArray().Select(u => u.GetString()!).ToArray());

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        var futuro = await admin.PostAsJsonAsync(url, new { saleDate = hoy.AddDays(2).ToString("yyyy-MM-dd"), name = "C", document = "CC 1", phone = "3", email = "c@example.com" });
        Assert.Equal("La venta no puede ser en el futuro", (await futuro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("saleDate")[0].GetString());
        var mismo = await admin.PostAsJsonAsync(url, new { saleDate = hoy.ToString("yyyy-MM-dd"), name = "C", document = "cc 66001100", phone = "3", email = "c@example.com" });
        Assert.Equal("Es el documento del propietario actual", (await mismo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("document")[0].GetString());
        var vacio = await admin.PostAsJsonAsync(url, new { name = "", document = "", phone = "", email = "" });
        var e = (await vacio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Elige la fecha de la venta", e.GetProperty("saleDate")[0].GetString());
        Assert.Equal("Escribe el correo o marca que no tiene", e.GetProperty("email")[0].GetString());

        var requestId = Guid.NewGuid();
        var body = new { requestId, saleDate = hoy.AddDays(-3).ToString("yyyy-MM-dd"), name = "Carla Compradora Prueba", document = "CC 66002200", phone = "300 111", email = "carla.compra@example.com" };
        var ok = await (await admin.PostAsJsonAsync(url, body)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("invited", ok.GetProperty("outcome").GetString());
        // Un reintento con la misma llave no repite nada.
        var otra = await (await admin.PostAsJsonAsync(url, body)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(ok.GetProperty("residentId").GetString(), otra.GetProperty("residentId").GetString());

        var despues = await admin.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Carla Compradora Prueba", despues.GetProperty("sellerName").GetString());
        var lista = await admin.GetFromJsonAsync<JsonElement>($"{Residents}?q=Vicente Vendedor");
        var cuentas = lista.GetProperty("items").EnumerateArray().ToDictionary(r => r.GetProperty("unit").GetString()!, r => r.GetProperty("account").GetString());
        Assert.Equal("retired", cuentas["B-403"]);
        Assert.Equal("invited", cuentas["B-404"]);

        // Comprador sin correo: queda sin cuenta.
        var sinCorreo = await admin.PostAsJsonAsync($"{Residents}/units/{Id("B-404")}/owner-change", new { saleDate = hoy.ToString("yyyy-MM-dd"), name = "Damián Sin Correo", document = "CC 66003300", phone = "300 222", noEmail = true });
        Assert.Equal("noAccount", (await sinCorreo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("outcome").GetString());
    }
}
