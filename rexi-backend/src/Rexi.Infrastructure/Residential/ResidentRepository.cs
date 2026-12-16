using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Rexi.Application.Residential.Residents;
using Rexi.Domain.Bookings;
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

    public async Task<IReadOnlyList<Resident>> OfUserAsync(Guid userId, CancellationToken ct) =>
        await (from r in db.Residents
               join u in db.Units on r.UnitId equals u.Id
               where r.UserId == userId && r.Account == ResidentAccount.Active && u.IsActive
               orderby r.CreatedAt
               select r).AsNoTracking().ToListAsync(ct);

    public async Task UnlinkAsync(Guid unitId, Guid userId, CancellationToken ct)
    {
        var link = await db.UnitResidents.FirstOrDefaultAsync(r => r.UnitId == unitId && r.UserId == userId, ct);
        if (link is not null) db.UnitResidents.Remove(link);
    }

    public async Task<IReadOnlyList<HouseholdMember>> FamilyAsync(Guid unitId, CancellationToken ct) =>
        await db.HouseholdMembers.AsNoTracking().Where(m => m.UnitId == unitId && m.RemovedAt == null).OrderBy(m => m.CreatedAt).ToListAsync(ct);

    public Task<HouseholdMember?> GetMemberAsync(Guid id, CancellationToken ct) => db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == id, ct);

    public void AddMember(HouseholdMember member) => db.HouseholdMembers.Add(member);

    public async Task<IReadOnlyList<Vehicle>> VehiclesOfAsync(Guid unitId, Guid userId, CancellationToken ct) =>
        await db.Vehicles.Where(v => v.UnitId == unitId && v.ResidentUserId == userId).ToListAsync(ct);

    public async Task<IReadOnlyList<HouseholdMember>> MembersAddedByAsync(Guid unitId, Guid userId, CancellationToken ct) =>
        await db.HouseholdMembers.Where(m => m.UnitId == unitId && m.AddedByUserId == userId && m.RemovedAt == null).ToListAsync(ct);

    public async Task<IReadOnlyList<Visit>> VisitsOfAsync(Guid unitId, Guid userId, CancellationToken ct) =>
        await db.Visits.Where(v => v.UnitId == unitId && v.ResidentUserId == userId && v.CancelledAt == null).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> BookingsOfAsync(Guid unitId, Guid userId, CancellationToken ct) =>
        await db.Bookings
            .Where(b => b.UnitId == unitId && b.BookedByUserId == userId && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Pending))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Resident>> TenantsWithContractAsync(CancellationToken ct) =>
        await db.Residents.Where(r => r.Relation == ResidentRelation.Tenant && r.Account != ResidentAccount.Retired && r.ContractEnd != null).ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

/// <summary>Avisos de residentes en desarrollo: quedan en el log. *Dato pendiente:* app y correo.</summary>
public sealed class LogResidentNotifier(ILogger<LogResidentNotifier> logger) : IResidentNotifier
{
    public Task NotifyAsync(Guid complexId, string to, string message, CancellationToken ct)
    {
        logger.LogInformation("Aviso para {To} del conjunto {ComplexId}: {Message}", to, complexId, message);
        return Task.CompletedTask;
    }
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
