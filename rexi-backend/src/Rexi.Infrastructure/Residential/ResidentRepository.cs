using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Residential;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Residential;

public sealed class ResidentRepository(RexiDbContext db) : IResidentRepository
{
    public async Task<IReadOnlyList<Resident>> ListAsync(Guid complexId, CancellationToken ct) =>
        await db.Residents.AsNoTracking().Where(r => r.ComplexId == complexId).ToListAsync(ct);

    public Task<Resident?> GetAsync(Guid id, CancellationToken ct) => db.Residents.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<Resident>> ByTokenHashAsync(string hash, CancellationToken ct) =>
        await db.Residents.Where(r => r.InviteTokenHash == hash).OrderBy(r => r.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Resident>> ByRequestAsync(Guid complexId, Guid requestId, CancellationToken ct) =>
        await db.Residents.AsNoTracking().Where(r => r.ComplexId == complexId && r.RequestId == requestId).OrderBy(r => r.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<ResidentUnitRow>> UnitsAsync(Guid complexId, CancellationToken ct)
    {
        var rows = await (from u in db.Units
                          join t in db.Towers on u.TowerId equals t.Id
                          where u.ComplexId == complexId && u.IsActive
                          orderby t.Name, u.Number
                          select new { u.Id, t.Name, u.Number }).AsNoTracking().ToListAsync(ct);
        // «Torre A» + «101» → «A-101», como `unitLabel` del frontend.
        return rows.Select(r => new ResidentUnitRow(r.Id, $"{Regex.Replace(r.Name, "^torre\\s+", "", RegexOptions.IgnoreCase)}-{r.Number}")).ToList();
    }

    public async Task<IReadOnlyList<Vehicle>> VehiclesAsync(Guid unitId, CancellationToken ct) =>
        await db.Vehicles.AsNoTracking().Where(v => v.UnitId == unitId).OrderBy(v => v.Plate).ToListAsync(ct);

    public async Task<IReadOnlyList<Visit>> VisitsAsync(Guid unitId, CancellationToken ct) =>
        await db.Visits.AsNoTracking().Where(v => v.UnitId == unitId).ToListAsync(ct);

    public async Task LinkAsync(Guid complexId, Guid unitId, Guid userId, ResidentRelation relation, CancellationToken ct)
    {
        if (await db.UnitResidents.AnyAsync(r => r.UnitId == unitId && r.UserId == userId, ct)) return;
        db.UnitResidents.Add(new UnitResident { ComplexId = complexId, UnitId = unitId, UserId = userId, Relation = relation });
    }

    public void Add(Resident resident) => db.Residents.Add(resident);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

/// <summary>
/// Invitación de desarrollo: deja constancia en el log, sin el enlace (es una credencial).
/// *Dato pendiente:* proveedor de correo (docs/architecture propone SendGrid).
/// </summary>
public sealed class LogInvitationSender(ILogger<LogInvitationSender> logger) : IInvitationSender
{
    public Task SendAsync(string email, string name, string token, DateTimeOffset expiresAt, CancellationToken ct)
    {
        logger.LogInformation("Invitación para activar la cuenta enviada a {Email}; vence el {ExpiresAt:yyyy-MM-dd}", email, expiresAt);
        return Task.CompletedTask;
    }
}
