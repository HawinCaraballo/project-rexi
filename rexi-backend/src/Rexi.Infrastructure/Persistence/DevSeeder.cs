using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Rexi.Domain.Enums;
using Rexi.Domain.Residential;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Identity;

namespace Rexi.Infrastructure.Persistence;

/// <summary>
/// Migra la base y crea los roles. En desarrollo crea además un usuario inventado por rol
/// (correos @ejemplo.test), solo si existe la variable Seed__DevPassword: nunca hay contraseñas en el repositorio.
/// </summary>
public static class DevSeeder
{
    /// <summary>Conjunto de ejemplo del prototipo (Mirador del Sinú, rexi-frontend › src/data/conjunto.ts).</summary>
    public static readonly Guid DemoComplexId = Guid.Parse("01938c2a-0000-7000-8000-000000000001");

    private static readonly (string Email, string Name, string Role, bool Complex)[] Users =
    [
        ("admin@ejemplo.test", "Carolina Ruiz", Roles.Admin, true),
        ("propietario@ejemplo.test", "Alejandro Sierra Banda", Roles.Owner, true),
        ("arrendatario@ejemplo.test", "Laura Méndez Ortiz", Roles.Tenant, true),
        ("porteria@ejemplo.test", "Jorge Pertuz", Roles.Guard, true),
        ("plataforma@ejemplo.test", "Equipo Rexi", Roles.SuperAdmin, false),
    ];

    public static async Task MigrateAndSeedAsync(IServiceProvider services, bool development, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<RexiDbContext>();
        await db.Database.MigrateAsync(ct);

        var roles = sp.GetRequiredService<RoleManager<AppRole>>();
        foreach (var role in Roles.All)
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new AppRole(role));

        await SeedInitialSuperAdminAsync(sp, ct);

        if (!development) return;
        await SeedDemoComplexAsync(db, ct);
        await SeedDemoResidentsAsync(db, ct);
        await SeedDemoParcelsAsync(db, ct);
        await SeedDemoFinesAsync(db, ct);
        await SeedDemoBookingsAsync(db, ct);
        await SeedDemoAnnouncementsAsync(db, ct);
        var password = sp.GetRequiredService<IConfiguration>()["Seed:DevPassword"];
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DevSeeder));
        if (string.IsNullOrWhiteSpace(password))
        {
            log.LogInformation("Sin Seed:DevPassword: no se crean usuarios de ejemplo.");
            return;
        }

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        foreach (var (email, name, role, complex) in Users)
        {
            var user = await users.FindByEmailAsync(email);
            if (user is not null)
            {
                // Una base creada antes del conjunto de ejemplo ya tiene el usuario: solo falta vincularlo.
                if (role == Roles.Admin) await LinkManagerAsync(db, user.Id, ct);
                await LinkResidentAsync(db, user.Id, role, ct);
                continue;
            }
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = name,
                ComplexId = complex ? DemoComplexId : null,
            };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                log.LogWarning("No se creó {Email}: {Errors}", email, string.Join(", ", created.Errors.Select(e => e.Code)));
                continue;
            }
            await users.AddToRoleAsync(user, role);
            if (role == Roles.Admin) await LinkManagerAsync(db, user.Id, ct);
            await LinkResidentAsync(db, user.Id, role, ct);
        }
        await SeedDemoPqrsAsync(db, ct);
    }

    /// <summary>
    /// Usuario inicial de la plataforma (SuperAdmin) en cualquier entorno, incluido producción, donde no hay registro público.
    /// Solo se crea si existen Seed:AdminEmail y Seed:AdminPassword (variables de entorno, nunca en el repositorio)
    /// y únicamente cuando ese correo aún no existe: no cambia la contraseña de un usuario existente.
    /// </summary>
    private static async Task SeedInitialSuperAdminAsync(IServiceProvider sp, CancellationToken ct)
    {
        var config = sp.GetRequiredService<IConfiguration>();
        var email = config["Seed:AdminEmail"]?.Trim();
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DevSeeder));
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        if (await users.FindByEmailAsync(email) is not null) return;

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = config["Seed:AdminName"]?.Trim() is { Length: > 0 } name ? name : "Equipo Rexi",
        };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            log.LogWarning("No se creó el SuperAdmin inicial: {Errors}", string.Join(", ", created.Errors.Select(e => e.Code)));
            return;
        }
        await users.AddToRoleAsync(user, Roles.SuperAdmin);
        log.LogInformation("SuperAdmin inicial creado.");
    }

    /// <summary>
    /// PQRS de ejemplo del prototipo (E08, todo inventado), con días hábiles relativos a hoy para ver cada plazo:
    /// vencida, por vencer, a tiempo, respondida, reabierta y las tres formas de cierre. Las de A-103 son de la arrendataria.
    /// </summary>
    private static async Task SeedDemoPqrsAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.PqrsCases.AnyAsync(p => p.ComplexId == DemoComplexId, ct)) return;
        var now = DateTimeOffset.UtcNow;
        var today = Rexi.Domain.Pqrs.PqrsRules.Day(now);
        DateOnly Back(int businessDays)
        {
            var d = today;
            for (var k = 0; k < businessDays;)
            {
                d = d.AddDays(-1);
                if (Rexi.Domain.Pqrs.ColombiaHolidays.IsBusinessDay(d)) k++;
            }
            return d;
        }
        DateTimeOffset At(DateOnly d, int hour) => new DateTimeOffset(d.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.FromHours(-5)).ToUniversalTime();
        var people = await db.Residents.Where(r => r.ComplexId == DemoComplexId).ToListAsync(ct);
        async Task<Resident?> Who(string tower, string number, ResidentRelation? relation = null)
        {
            var unit = await UnitAsync(db, tower, number, ct);
            return unit is null ? null : people.FirstOrDefault(r => r.UnitId == unit.Id && (relation is null || r.Relation == relation));
        }
        Rexi.Domain.Pqrs.PqrsCase? Add(Resident? r, int seq, Rexi.Domain.Pqrs.PqrsType type, Rexi.Domain.Pqrs.PqrsCategory cat, string text, DateTimeOffset at,
            Rexi.Domain.Pqrs.PqrsStatus status = Rexi.Domain.Pqrs.PqrsStatus.Received)
        {
            if (r is null) return null;
            var p = new Rexi.Domain.Pqrs.PqrsCase
            {
                ComplexId = DemoComplexId, Year = today.Year, Sequence = seq, UnitId = r.UnitId, AuthorResidentId = r.Id, AuthorUserId = r.UserId ?? Guid.Empty,
                AuthorName = r.FullName, Type = type, Category = cat, Text = text, Status = status, CreatedAt = at, DeadlineFrom = at,
            };
            Ev(p, Rexi.Domain.Pqrs.PqrsEventKind.Filed, r.FullName, null, at);
            db.PqrsCases.Add(p);
            return p;
        }
        static void Ev(Rexi.Domain.Pqrs.PqrsCase? p, Rexi.Domain.Pqrs.PqrsEventKind kind, string by, string? text, DateTimeOffset at) =>
            p?.Events.Add(new Rexi.Domain.Pqrs.PqrsEvent { CaseId = p.Id, Kind = kind, By = by, Text = text, At = at });
        const string admin1 = "Carolina Ruiz", admin2 = "Andrés Lora";
        var laura = await Who("A", "103", ResidentRelation.Tenant);

        Add(laura, 41, Rexi.Domain.Pqrs.PqrsType.Complaint, Rexi.Domain.Pqrs.PqrsCategory.Noise,
            "Desde hace dos semanas hay música alta después de las 23:00 los fines de semana, del piso de arriba.", At(Back(2), 21));

        var p36 = Add(laura, 36, Rexi.Domain.Pqrs.PqrsType.Petition, Rexi.Domain.Pqrs.PqrsCategory.Maintenance,
            "La lámpara del pasillo del primer piso de la Torre A está fundida.", At(Back(12), 8), Rexi.Domain.Pqrs.PqrsStatus.Answered);
        Ev(p36, Rexi.Domain.Pqrs.PqrsEventKind.Note, admin1, "Ya pedimos el repuesto al proveedor.", At(Back(10), 10));
        Ev(p36, Rexi.Domain.Pqrs.PqrsEventKind.Answer, admin2, "Cambiamos la lámpara. Gracias por avisar.", At(today.AddDays(-2), 15));
        if (p36 is not null) p36.AnsweredAt = At(today.AddDays(-2), 15);

        var p30 = Add(laura, 30, Rexi.Domain.Pqrs.PqrsType.Claim, Rexi.Domain.Pqrs.PqrsCategory.Billing,
            "En la cuota del mes pasado me cobraron el parqueadero dos veces.", At(Back(20), 9), Rexi.Domain.Pqrs.PqrsStatus.InProgress);
        Ev(p30, Rexi.Domain.Pqrs.PqrsEventKind.Answer, admin1, "Revisamos y el cobro es correcto: son dos parqueaderos asignados.", At(Back(15), 11));
        Ev(p30, Rexi.Domain.Pqrs.PqrsEventKind.Reopened, laura?.FullName ?? "", "Solo tengo un parqueadero. El segundo es de la unidad A-104.", At(Back(5), 19));
        Ev(p30, Rexi.Domain.Pqrs.PqrsEventKind.Note, admin1, "Lo estamos revisando con el contador.", At(Back(3), 9));
        if (p30 is not null) { p30.Reopened = true; p30.DeadlineFrom = At(Back(5), 19); }

        var p22 = Add(laura, 22, Rexi.Domain.Pqrs.PqrsType.Suggestion, Rexi.Domain.Pqrs.PqrsCategory.Other,
            "Sería útil un bicicletero cubierto cerca de la portería.", At(today.AddDays(-60), 18), Rexi.Domain.Pqrs.PqrsStatus.Closed);
        Ev(p22, Rexi.Domain.Pqrs.PqrsEventKind.Answer, admin1, "Lo llevamos al consejo. Queda en el presupuesto del próximo año.", At(today.AddDays(-54), 10));
        Ev(p22, Rexi.Domain.Pqrs.PqrsEventKind.Closed, "Cierre automático", null, At(today.AddDays(-49), 10));
        if (p22 is not null) { p22.AnsweredAt = At(today.AddDays(-54), 10); p22.Closure = Rexi.Domain.Pqrs.PqrsClosure.Automatic; p22.ClosedAt = At(today.AddDays(-49), 10); }

        Add(await Who("A", "404"), 28, Rexi.Domain.Pqrs.PqrsType.Petition, Rexi.Domain.Pqrs.PqrsCategory.Maintenance,
            "Hay una filtración en el techo del parqueadero, sobre el puesto 18.", At(Back(18), 7));
        var veronica = await Who("B", "503");
        var p33 = Add(veronica, 33, Rexi.Domain.Pqrs.PqrsType.Complaint, Rexi.Domain.Pqrs.PqrsCategory.Security,
            "La puerta peatonal queda abierta de noche porque el brazo hidráulico está dañado.", At(Back(14), 22), Rexi.Domain.Pqrs.PqrsStatus.InProgress);
        Ev(p33, Rexi.Domain.Pqrs.PqrsEventKind.Note, admin2, "Pedimos cotización para cambiar el brazo.", At(Back(12), 9));
        Add(veronica, 35, Rexi.Domain.Pqrs.PqrsType.Complaint, Rexi.Domain.Pqrs.PqrsCategory.Noise,
            "El perro de un vecino ladra toda la mañana cuando quedan solos.", At(Back(13), 8));
        Add(await Who("A", "503"), 40, Rexi.Domain.Pqrs.PqrsType.Petition, Rexi.Domain.Pqrs.PqrsCategory.Other,
            "Necesito el paz y salvo para vender el apartamento.", At(Back(1), 12));
        var p25 = Add(await Who("A", "504", ResidentRelation.Tenant), 25, Rexi.Domain.Pqrs.PqrsType.Petition, Rexi.Domain.Pqrs.PqrsCategory.Other,
            "Necesito un certificado de residencia para un trámite.", At(today.AddDays(-30), 9), Rexi.Domain.Pqrs.PqrsStatus.Closed);
        Ev(p25, Rexi.Domain.Pqrs.PqrsEventKind.Closed, "Cierre por fin de contrato", null, At(today.AddDays(-15), 23));
        if (p25 is not null) { p25.Closure = Rexi.Domain.Pqrs.PqrsClosure.ContractEnded; p25.ClosedAt = At(today.AddDays(-15), 23); }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// 2 torres × 5 pisos × 4 apartamentos = 40 unidades. Esquineros (01 y 04) de 72 m² = 2,8125 %;
    /// interiores (02 y 03) de 56 m² = 2,1875 %. Suma: 100 % exacto. B-502 sin parqueadero. Todo inventado.
    /// </summary>
    private static async Task SeedDemoComplexAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.Complexes.AnyAsync(c => c.Id == DemoComplexId, ct)) return;

        db.Complexes.Add(new Complex
        {
            Id = DemoComplexId,
            Name = "Conjunto Residencial Mirador del Sinú",
            Nit = "900.000.001-0",
            Address = "Calle 00 # 00-00",
            City = "Montería",
            FeeMethod = FeeMethod.Coefficient,
            AnnualBudget = 307_200_000m,
            PaymentDeadlineDay = 15,
        });

        foreach (var letter in new[] { "A", "B" })
        {
            var tower = new Tower { ComplexId = DemoComplexId, Name = $"Torre {letter}", Floors = 5, CreatedAt = DateTimeOffset.UtcNow };
            db.Towers.Add(tower);
            for (var floor = 1; floor <= 5; floor++)
            for (var apt = 1; apt <= 4; apt++)
            {
                var number = $"{floor}0{apt}";
                var corner = apt is 1 or 4;
                var key = $"{letter}-{number}";
                var noParking = key == "B-502";
                db.Units.Add(new Unit
                {
                    ComplexId = DemoComplexId,
                    TowerId = tower.Id,
                    Number = number,
                    Floor = floor,
                    AreaSqm = corner ? 72 : 56,
                    Coefficient = corner ? 2.8125m : 2.1875m,
                    AssignedParking = noParking ? 0 : 1,
                    ParkingSlots = noParking ? [] : [$"P-{key}"],
                    Storage = apt == 1 ? $"D-{key}" : null,
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>El propietario y el arrendatario de ejemplo viven en A-103 (inventado, igual que el prototipo).</summary>
    private static async Task LinkResidentAsync(RexiDbContext db, Guid userId, string role, CancellationToken ct)
    {
        if (role != Roles.Owner && role != Roles.Tenant) return;
        var unit = await UnitAsync(db, "A", "103", ct);
        if (unit is null) return;
        // Su fila en el directorio de residentes (E06), con la cuenta activa.
        if (!await db.Residents.AnyAsync(r => r.UserId == userId, ct))
        {
            var owner = role == Roles.Owner;
            db.Residents.Add(new Resident
            {
                ComplexId = DemoComplexId, UnitId = unit.Id, UserId = userId,
                Relation = owner ? ResidentRelation.Owner : ResidentRelation.Tenant,
                FullName = owner ? "Alejandro Sierra Banda" : "Laura Méndez Ortiz",
                Document = owner ? "CC 9900000103" : "CC 9900000113",
                Phone = owner ? "+57 300 000 0103" : "+57 300 000 0113",
                Email = owner ? "propietario@ejemplo.test" : "arrendatario@ejemplo.test",
                Account = ResidentAccount.Active, AccountAt = DateTimeOffset.UtcNow,
                // Contrato de ejemplo de la arrendataria: empezó hace 5 meses y termina en 7 (CU-1.06.08).
                ContractStart = owner ? null : DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-5),
                ContractEnd = owner ? null : DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(7),
                CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync(ct);
        }
        if (await db.UnitResidents.AnyAsync(r => r.UserId == userId, ct)) return;
        db.UnitResidents.Add(new UnitResident
        {
            ComplexId = DemoComplexId,
            UnitId = unit.Id,
            UserId = userId,
            Relation = role == Roles.Owner ? ResidentRelation.Owner : ResidentRelation.Tenant,
        });
        await db.SaveChangesAsync(ct);
    }

    private static Task<Unit?> UnitAsync(RexiDbContext db, string tower, string number, CancellationToken ct) =>
        db.Units.Where(u => u.ComplexId == DemoComplexId && u.Number == number)
            .Join(db.Towers.Where(t => t.Name == $"Torre {tower}"), u => u.TowerId, t => t.Id, (u, _) => u)
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Residentes de ejemplo sin acceso, para ver cada estado del directorio (inventados, como en el prototipo):
    /// invitado, enlace vencido, sin cuenta y retirado. Sus enlaces no sirven: nadie conoce el token.
    /// </summary>
    private static async Task SeedDemoResidentsAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.Residents.AnyAsync(r => r.ComplexId == DemoComplexId && r.UserId == null, ct)) return;
        var now = DateTimeOffset.UtcNow;
        var people = new (string Tower, string Number, ResidentRelation Relation, string Name, string Doc, string? Email, ResidentAccount Account, int DaysAgo)[]
        {
            ("A", "404", ResidentRelation.Owner, "Tomás Galeano Peña", "CC 9900000404", "tomas.galeano@example.com", ResidentAccount.Invited, 2),
            ("B", "503", ResidentRelation.Owner, "Verónica Alean Medina", "CC 9900000503", "veronica.alean@example.com", ResidentAccount.Invited, 10),
            ("A", "503", ResidentRelation.Owner, "Emilio Paternina Cruz", "CC 9900000513", null, ResidentAccount.NoAccount, 25),
            ("A", "504", ResidentRelation.Tenant, "Paola Andrea Cantillo", "CC 9900000524", "paola.cantillo@example.com", ResidentAccount.Retired, 15),
        };
        foreach (var p in people)
        {
            var unit = await UnitAsync(db, p.Tower, p.Number, ct);
            if (unit is null) continue;
            var at = now.AddDays(-p.DaysAgo);
            db.Residents.Add(new Resident
            {
                ComplexId = DemoComplexId, UnitId = unit.Id, Relation = p.Relation, FullName = p.Name, Document = p.Doc,
                Phone = $"+57 300 000 0{p.Number}", Email = p.Email, LivesInUnit = true, Account = p.Account, AccountAt = at,
                NoAccountReason = p.Account == ResidentAccount.NoAccount ? NoAccountReason.NoEmail : null,
                InviteTokenHash = p.Account == ResidentAccount.Invited ? Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)) : null,
                InviteExpiresAt = p.Account == ResidentAccount.Invited ? at.AddDays(7) : null,
                CreatedAt = at, UpdatedAt = at,
            });
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Zonas comunes y reservas de ejemplo del prototipo (E07, todo inventado), con días relativos a hoy.
    /// Salón social con aprobación y cerrado los lunes; Zona BBQ y Cancha múltiple al instante.
    /// </summary>
    private static async Task SeedDemoBookingsAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.BookingZones.AnyAsync(z => z.ComplexId == DemoComplexId, ct)) return;
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(-5)).DateTime);
        static List<Rexi.Domain.Bookings.ZoneDay> Days(int opens, int closes, params int[] closed) =>
            Enumerable.Range(0, 7).Where(d => !closed.Contains(d)).Select(d => new Rexi.Domain.Bookings.ZoneDay { Day = d, Opens = opens, Closes = closes }).ToList();
        Rexi.Domain.Bookings.BookingZone Zone(string name, int capacity, int block, int notice, int cancel, int max, bool approval, List<Rexi.Domain.Bookings.ZoneDay> days, int order)
        {
            var z = new Rexi.Domain.Bookings.BookingZone
            {
                ComplexId = DemoComplexId, Name = name, Capacity = capacity, BlockHours = block, NoticeDays = notice, CancelHours = cancel,
                MaxPerMonth = max, RequiresApproval = approval, Schedule = days, CreatedAt = now.AddSeconds(order), UpdatedAt = now,
            };
            db.BookingZones.Add(z);
            return z;
        }
        var salon = Zone("Salón social", 60, 4, 3, 48, 1, true, Days(10, 22, 1), 0);
        var bbq = Zone("Zona BBQ", 20, 3, 1, 24, 2, false, Days(12, 21), 1);
        var cancha = Zone("Cancha múltiple", 12, 1, 0, 2, 8, false, Days(6, 21), 2);
        db.ZoneClosures.Add(new Rexi.Domain.Bookings.ZoneClosure
        {
            ComplexId = DemoComplexId, ZoneId = salon.Id, From = today.AddDays(5), To = today.AddDays(5), Reason = "Pintura del salón", CreatedAt = now,
        });

        var people = await db.Residents.Where(r => r.ComplexId == DemoComplexId && r.LivesInUnit).ToListAsync(ct);
        async Task Add(string tower, string number, Rexi.Domain.Bookings.BookingZone z, int days, int hour, int count,
            Rexi.Domain.Bookings.BookingStatus status, string? note = null, string? reason = null)
        {
            var unit = await UnitAsync(db, tower, number, ct);
            if (unit is null) return;
            var who = people.FirstOrDefault(r => r.UnitId == unit.Id);
            db.Bookings.Add(new Rexi.Domain.Bookings.Booking
            {
                ComplexId = DemoComplexId, ZoneId = z.Id, UnitId = unit.Id, BookedByUserId = who?.UserId ?? Guid.Empty,
                BookedByName = who?.FullName ?? $"Residente {tower}-{number}", Date = today.AddDays(days), Hour = hour, EndHour = hour + z.BlockHours,
                People = count, Note = note, CancelHours = z.CancelHours, Status = status, Reason = reason, CreatedAt = now.AddDays(Math.Min(days, 0) - 3),
            });
        }
        var ok = Rexi.Domain.Bookings.BookingStatus.Confirmed;
        var pending = Rexi.Domain.Bookings.BookingStatus.Pending;
        var cancelled = Rexi.Domain.Bookings.BookingStatus.Cancelled;
        await Add("A", "103", bbq, 2, 15, 12, ok);
        await Add("A", "103", salon, 9, 18, 40, pending, "Cumpleaños");
        await Add("A", "103", cancha, -6, 7, 10, ok);
        await Add("A", "103", bbq, -19, 12, 8, cancelled, reason: "Cancelaste la reserva");
        await Add("A", "103", salon, -13, 18, 45, Rexi.Domain.Bookings.BookingStatus.Rejected,
            reason: "Rechazada por la administración: el salón estaba en mantenimiento esa fecha");
        await Add("A", "103", salon, -33, 14, 30, cancelled, reason: "Se canceló sola: la administración no respondió a tiempo");
        await Add("B", "101", bbq, 2, 12, 15, ok);
        await Add("A", "104", salon, 8, 18, 50, ok);
        await Add("B", "301", salon, 16, 14, 30, pending, "Primera comunión");
        await Add("B", "203", cancha, 1, 7, 10, ok);
        await Add("A", "302", salon, 4, 14, 25, pending);
        // La del prototipo que se cancela sola hoy a las 14:00 si nadie responde (pasada esa hora la cancela el worker).
        await Add("B", "401", salon, 1, 14, 20, pending, "Reunión familiar");
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Encomiendas de ejemplo del ticket E07 (todo inventado), con horas relativas a hoy. Códigos de retiro del prototipo:
    /// A-103 4821, B-101 7360, A-404 1597, B-302 2684.
    /// </summary>
    /// <summary>Los comunicados del prototipo (`comunicados/datos.ts`), con fechas relativas a hoy. Sin lecturas de ejemplo.</summary>
    private static async Task SeedDemoAnnouncementsAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.Announcements.AnyAsync(a => a.ComplexId == DemoComplexId, ct)) return;
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(-5)).DateTime);
        var torreB = await db.Towers.Where(t => t.ComplexId == DemoComplexId && t.Name == "Torre B").Select(t => t.Id).FirstAsync(ct);
        DateTimeOffset At(int days, int hour) => new DateTimeOffset(today.AddDays(days).ToDateTime(new TimeOnly(hour, 0)), TimeSpan.FromHours(-5)).ToUniversalTime();
        void Add(string title, string body, int days, int hour, Rexi.Domain.Announcements.AnnouncementStatus status,
            Rexi.Domain.Announcements.AudienceRole role = Rexi.Domain.Announcements.AudienceRole.All, List<Guid>? towers = null,
            int? importantDays = null, bool edited = false, string? attachment = null)
        {
            db.Announcements.Add(new Rexi.Domain.Announcements.Announcement
            {
                ComplexId = DemoComplexId, Title = title, Body = body, Status = status, PublishAt = At(days, hour), Role = role,
                Audience = towers is null ? Rexi.Domain.Announcements.AudienceKind.Complex : Rexi.Domain.Announcements.AudienceKind.Towers,
                TowerIds = towers ?? [], ImportantUntil = importantDays is { } d ? today.AddDays(d) : null, Edited = edited,
                AttachmentName = attachment, AuthorName = "Carolina Ruiz", CreatedAt = At(days, hour),
                WithdrawnAt = status == Rexi.Domain.Announcements.AnnouncementStatus.Withdrawn ? now : null,
            });
        }
        Add("Corte de agua el martes", "La empresa de acueducto suspende el servicio el martes de 8:00 a 14:00 por mantenimiento de la red. Llenen recipientes con anticipación. Los tanques del conjunto cubren el primer piso.",
            -1, 8, Rexi.Domain.Announcements.AnnouncementStatus.Published, importantDays: 4);
        Add("Pintura de fachada de la Torre B", "Desde el lunes 4 de enero se pinta la fachada de la Torre B. Durante dos semanas habrá andamios del lado del parqueadero de visitantes.",
            9, 9, Rexi.Domain.Announcements.AnnouncementStatus.Scheduled, towers: [torreB]);
        // El adjunto del prototipo no existe como archivo: se guarda solo el nombre y la descarga responde «no tiene adjunto».
        Add("Asamblea ordinaria 2027", "La asamblea ordinaria será el sábado 13 de marzo a las 9:00 en el salón social. Llega la convocatoria formal con el orden del día y el formato de poder.",
            -6, 10, Rexi.Domain.Announcements.AnnouncementStatus.Published, Rexi.Domain.Announcements.AudienceRole.Owner, edited: true, attachment: "convocatoria-asamblea.pdf");
        Add("Horario de la piscina en diciembre", "En diciembre la piscina abre de martes a domingo de 9:00 a 19:00. Los lunes se cierra para mantenimiento.",
            -10, 9, Rexi.Domain.Announcements.AnnouncementStatus.Published);
        Add("Fumigación de zonas comunes", "La fumigación de zonas comunes será el sábado de 7:00 a 11:00. Mantengan a las mascotas adentro.",
            -16, 9, Rexi.Domain.Announcements.AnnouncementStatus.Withdrawn);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Multas de ejemplo (datos inventados) en cada estado que se ve en pantalla. «Firme» y «Cobrada» no se siembran:
    /// se cobrarían en la próxima cuota generada y cambiarían los totales de las pruebas y de la demo.
    /// </summary>
    private static async Task SeedDemoFinesAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.Fines.AnyAsync(f => f.ComplexId == DemoComplexId, ct)) return;
        var now = DateTimeOffset.UtcNow;
        var by = Guid.Parse("01938c2a-0000-7000-8000-0000000000f1");
        async Task AddAsync(string tower, string number, string offense, string description, Func<Rexi.Domain.Fines.Fine, DateTimeOffset, IEnumerable<Rexi.Domain.Fines.FineEvent?>> flow, TimeSpan ago)
        {
            if ((await UnitAsync(db, tower, number, ct)) is not { } unit) return;
            var at = now - ago;
            var fine = new Rexi.Domain.Fines.Fine
            {
                ComplexId = DemoComplexId, UnitId = unit.Id, Offense = offense, Description = description,
                ProposedBy = by, ProposedByName = "Jorge Pertuz", CreatedAt = at,
            };
            db.Fines.Add(fine);
            db.FineEvents.Add(fine.Propose(at));
            foreach (var e in flow(fine, at)) if (e is not null) db.FineEvents.Add(e);
        }

        await AddAsync("B", "101", "Música a alto volumen", "Pasadas las 11 p. m. en el apartamento.", (f, at) => [], TimeSpan.FromHours(3));
        await AddAsync("B", "201", "Mascota suelta", "Perro sin correa en la zona verde.", (f, at) => [f.Approve(120_000, "Carolina Ruiz", at.AddHours(1))], TimeSpan.FromDays(1));
        await AddAsync("A", "404", "Basura en el pasillo", "Bolsas fuera del cuarto de basuras.", (f, at) =>
        [
            f.Approve(60_000, "Carolina Ruiz", at.AddHours(1)),
            f.Appeal("Las bolsas eran de otra unidad.", null, "Residente de A-404", at.AddHours(5)),
        ], TimeSpan.FromDays(2));
        await AddAsync("B", "302", "Parqueo en zona de visitantes", "Vehículo estacionado dos días.", (f, at) => [f.Reject("No hay evidencia suficiente.", "Carolina Ruiz", at.AddHours(2))], TimeSpan.FromDays(6));
        await AddAsync("B", "301", "Ruido de obra fuera de horario", "Taladro un domingo.", (f, at) =>
        [
            f.Approve(90_000, "Carolina Ruiz", at.AddHours(1)),
            f.Appeal("La obra tenía permiso.", null, "Residente de B-301", at.AddHours(8)),
            f.ResolveAppeal(true, "Presentó el permiso de la administración.", "Carolina Ruiz", at.AddDays(1)),
        ], TimeSpan.FromDays(8));
        await AddAsync("A", "102", "Balcón con ropa tendida", "Reincidencia registrada.", (f, at) =>
        [
            f.Approve(40_000, "Carolina Ruiz", at.AddHours(1)),
            f.Annul("El vigilante se equivocó de unidad.", "Carolina Ruiz", at.AddHours(6)),
        ], TimeSpan.FromDays(10));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Hora de la encomienda de ejemplo «entregada hoy»: hace 30 minutos, sin pasarse al día anterior en Colombia
    /// (entre las 00:00 y las 00:30 queda a la medianoche).
    /// </summary>
    public static DateTimeOffset DemoDeliveryAt(DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(Colombia.Local(now).DateTime);
        var midnight = Colombia.At(today, TimeOnly.MinValue);
        var halfHourAgo = now.AddMinutes(-30);
        return (halfHourAgo < midnight ? midnight : halfHourAgo).ToUniversalTime();
    }

    private static async Task SeedDemoParcelsAsync(RexiDbContext db, CancellationToken ct)
    {
        if (await db.Parcels.AnyAsync(p => p.ComplexId == DemoComplexId, ct)) return;
        var now = DateTimeOffset.UtcNow;
        async Task<Guid?> Unit(string tower, string number) => (await UnitAsync(db, tower, number, ct))?.Id;
        var codes = new[] { ("A", "103", "4821"), ("B", "101", "7360"), ("A", "404", "1597"), ("B", "302", "2684") };
        foreach (var (tower, number, code) in codes)
            if (await Unit(tower, number) is { } id)
                db.ParcelPickupCodes.Add(new Rexi.Domain.Parcels.ParcelPickupCode { UnitId = id, ComplexId = DemoComplexId, Code = code, CreatedAt = now });

        void Add(Guid? unit, Rexi.Domain.Parcels.ParcelKind kind, string sender, TimeSpan ago, string? recipient = null, bool reminded = false, Guid? delivery = null) =>
            db.Parcels.Add(new Rexi.Domain.Parcels.Parcel
            {
                ComplexId = DemoComplexId, UnitId = unit, Kind = kind, Sender = sender, Recipient = recipient, ArrivedAt = now - ago,
                ReminderSentAt = reminded ? now.AddDays(-1) : null, DeliveryId = delivery,
            });
        Add(await Unit("A", "103"), Rexi.Domain.Parcels.ParcelKind.Package, "Tienda Ejemplo", TimeSpan.FromHours(2));
        Add(await Unit("A", "103"), Rexi.Domain.Parcels.ParcelKind.Envelope, "Banco Ficticio", TimeSpan.FromHours(18));
        Add(await Unit("B", "101"), Rexi.Domain.Parcels.ParcelKind.Package, "Mensajería Ejemplo", TimeSpan.FromMinutes(20));
        Add(await Unit("A", "404"), Rexi.Domain.Parcels.ParcelKind.Document, "Notaría de Ejemplo", TimeSpan.FromDays(4), reminded: true);
        Add(null, Rexi.Domain.Parcels.ParcelKind.Package, "Tienda Ejemplo", TimeSpan.FromHours(2.5), recipient: "Laura M.");
        if (await Unit("B", "302") is { } b302)
        {
            var log = new Rexi.Domain.Gate.GateEvent
            {
                ComplexId = DemoComplexId, UnitId = b302, Kind = Rexi.Domain.Gate.GateEventKind.Parcel, Who = "Sofía Castro | Con código",
                UnitLabel = "B-302", Note = "1 encomienda entregada", At = DemoDeliveryAt(now),
            };
            var d = new Rexi.Domain.Parcels.ParcelDelivery
            {
                ComplexId = DemoComplexId, UnitId = b302, ReceivedBy = "Sofía Castro", Method = Rexi.Domain.Parcels.ParcelDeliveryMethod.Code,
                At = log.At, GateEventId = log.Id,
            };
            db.GateEvents.Add(log);
            db.ParcelDeliveries.Add(d);
            Add(b302, Rexi.Domain.Parcels.ParcelKind.Package, "Tienda Ejemplo", TimeSpan.FromHours(22), delivery: d.Id);
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task LinkManagerAsync(RexiDbContext db, Guid userId, CancellationToken ct)
    {
        if (await db.ComplexManagers.IgnoreQueryFilters().AnyAsync(m => m.ComplexId == DemoComplexId && m.UserId == userId, ct)) return;
        db.ComplexManagers.Add(new ComplexManager { ComplexId = DemoComplexId, UserId = userId });
        await db.SaveChangesAsync(ct);
    }
}
