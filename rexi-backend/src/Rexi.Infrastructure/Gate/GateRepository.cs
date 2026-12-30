using Microsoft.EntityFrameworkCore;
using Rexi.Application.Gate;
using Rexi.Domain.Gate;
using Rexi.Domain.Incidents;
using Rexi.Domain.Residential;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Gate;

public sealed class GateRepository(RexiDbContext db) : IGateRepository
{
    public async Task<IReadOnlyList<GateUnitRow>> UnitsAsync(Guid complexId, CancellationToken ct)
    {
        var rows = await (from u in db.Units
                          join t in db.Towers on u.TowerId equals t.Id
                          where u.ComplexId == complexId && u.IsActive
                          orderby t.Name, u.Number
                          select new { u.Id, t.Name, u.Number, u.ParkingSlots }).AsNoTracking().ToListAsync(ct);
        // «Torre A» + «101» → «A-101», como `unitLabel` del frontend.
        return rows.Select(r => new GateUnitRow(r.Id, $"{System.Text.RegularExpressions.Regex.Replace(r.Name, "^torre\\s+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase)}-{r.Number}", r.ParkingSlots)).ToList();
    }

    public async Task<IReadOnlyList<Vehicle>> VehiclesByPlateAsync(Guid complexId, string plate, CancellationToken ct) =>
        await db.Vehicles.AsNoTracking().Where(v => v.ComplexId == complexId && (v.Plate == plate || v.AuthorizedPlate == plate)).ToListAsync(ct);

    public Task<Vehicle?> GetVehicleAsync(Guid id, CancellationToken ct) => db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<bool> IsUnitVehicleAsync(Guid unitId, string plate, CancellationToken ct) =>
        db.Vehicles.AnyAsync(v => v.UnitId == unitId && v.Status == VehicleStatus.Approved && v.Plate == plate, ct);

    public async Task<IReadOnlyList<Visit>> VisitsByPlateAsync(Guid complexId, string plate, CancellationToken ct) =>
        await db.Visits.Where(v => v.ComplexId == complexId && v.Plate == plate && v.CancelledAt == null).OrderByDescending(v => v.StartsAt).Take(10).ToListAsync(ct);

    public Task<Visit?> VisitByCodeAsync(string code, CancellationToken ct)
    {
        var token = code.ToLowerInvariant();
        return db.Visits.FirstOrDefaultAsync(v => v.ShortCode == code || v.QrToken == token, ct);
    }

    public Task<Visit?> GetVisitAsync(Guid id, CancellationToken ct) => db.Visits.FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<IReadOnlyList<Visit>> VisitsOfUnitAsync(Guid unitId, CancellationToken ct) =>
        await db.Visits.AsNoTracking().Where(v => v.UnitId == unitId && v.CancelledAt == null).OrderBy(v => v.StartsAt).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> KnownPlatesAsync(Guid complexId, CancellationToken ct) =>
        await db.Vehicles.Where(v => v.ComplexId == complexId).Select(v => v.Plate)
            .Concat(db.Visits.Where(v => v.ComplexId == complexId && v.Plate != null).Select(v => v.Plate!))
            .Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<GateResidentRow>> ResidentsOfUnitAsync(Guid unitId, CancellationToken ct) =>
        await (from r in db.UnitResidents
               join u in db.Users on r.UserId equals u.Id
               where r.UnitId == unitId && u.IsActive
               orderby r.Relation
               select new GateResidentRow(u.FullName, r.Relation, u.PhoneNumber)).ToListAsync(ct);

    public async Task<IReadOnlyList<GatePersonRow>> PeopleAsync(Guid complexId, Guid? unitId, CancellationToken ct)
    {
        var residents = await db.Residents
            .Where(r => r.ComplexId == complexId && r.Account != ResidentAccount.Retired && (unitId == null || r.UnitId == unitId))
            .Select(r => new GatePersonRow(r.Id, r.UnitId, r.FullName, r.Relation == ResidentRelation.Owner ? "Propietario" : "Arrendatario", r.Document))
            .ToListAsync(ct);
        var family = await db.HouseholdMembers
            .Where(m => m.ComplexId == complexId && m.RemovedAt == null && (unitId == null || m.UnitId == unitId))
            .Select(m => new GatePersonRow(m.Id, m.UnitId, m.FullName, "Núcleo familiar", m.Document))
            .ToListAsync(ct);
        // La misma persona puede tener más de una fila en la unidad (invitada y luego activa, o del seed): una sola por documento.
        return residents.Concat(family)
            .GroupBy(p => (p.UnitId, Key: new string(p.Document.Where(char.IsDigit).ToArray())))
            .Select(g => g.First())
            .ToList();
    }

    public Task<Guid?> FirstResidentAsync(Guid unitId, CancellationToken ct) =>
        db.UnitResidents.Where(r => r.UnitId == unitId).OrderBy(r => r.Relation).Select(r => (Guid?)r.UserId).FirstOrDefaultAsync(ct);

    public Task<bool> ShortCodeExistsAsync(string code, CancellationToken ct) => db.Visits.AnyAsync(v => v.ShortCode == code, ct);

    public async Task<(int Inside, int Parked)> CountInsideAsync(Guid complexId, CancellationToken ct)
    {
        var inside = db.Visits.Where(v => v.ComplexId == complexId && v.EnteredAt != null && v.ExitedAt == null);
        return (await inside.CountAsync(ct), await inside.CountAsync(v => v.UsesVisitorParking, ct));
    }

    public Task<GateEventKind?> LastVehicleMoveAsync(Guid vehicleId, CancellationToken ct) =>
        db.GateEvents.Where(e => e.VehicleId == vehicleId && e.UndoneAt == null && e.VoidedBy == null && (e.Kind == GateEventKind.Resident || e.Kind == GateEventKind.Exit))
            .OrderByDescending(e => e.At).Select(e => (GateEventKind?)e.Kind).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<GateEvent>> VisitMovesAsync(Guid visitId, CancellationToken ct) =>
        await db.GateEvents.AsNoTracking().Where(e => e.VisitId == visitId && e.UndoneAt == null && e.VoidedBy == null && (e.Kind == GateEventKind.Entry || e.Kind == GateEventKind.Exit)).ToListAsync(ct);

    public Task<GateEvent?> GetEventAsync(Guid id, CancellationToken ct) => db.GateEvents.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<GateEvent>> EventsAsync(Guid complexId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        await db.GateEvents.AsNoTracking()
            .Where(e => e.ComplexId == complexId && e.UndoneAt == null && e.At >= from.ToUniversalTime() && e.At < to.ToUniversalTime())
            .OrderByDescending(e => e.At).ToListAsync(ct);

    public async Task<IReadOnlyList<Visit>> VisitsInsideAsync(Guid complexId, CancellationToken ct) =>
        await db.Visits.AsNoTracking().Where(v => v.ComplexId == complexId && v.EnteredAt != null && v.ExitedAt == null).OrderBy(v => v.EnteredAt).ToListAsync(ct);

    public async Task<IReadOnlyList<GateIncidentRow>> UrgentIncidentsAsync(Guid complexId, int max, CancellationToken ct) =>
        (await db.Incidents.AsNoTracking()
            .Where(i => i.ComplexId == complexId && i.Priority == IncidentPriority.Urgent && (i.Status == IncidentStatus.New || i.Status == IncidentStatus.InReview))
            .OrderBy(i => i.CreatedAt).Take(max).ToListAsync(ct))
        .Select(i => new GateIncidentRow(i.Id, i.Code, i.Location, i.CreatedAt)).ToList();

    public async Task<IReadOnlyList<Visit>> ArrivingVisitsAsync(Guid complexId, DateTimeOffset now, DateTimeOffset until, int max, CancellationToken ct)
    {
        var (from, to) = (now.ToUniversalTime(), until.ToUniversalTime());
        return await db.Visits.AsNoTracking()
            .Where(v => v.ComplexId == complexId && v.Kind == VisitKind.OneTime && v.CancelledAt == null && v.EnteredAt == null && v.StartsAt <= to && v.EndsAt > from)
            .OrderBy(v => v.StartsAt).Take(max).ToListAsync(ct);
    }

    public Task<Rexi.Application.Rules.RuleSet> RulesAsync(Guid complexId, CancellationToken ct) =>
        Rexi.Application.Rules.RuleSet.LoadAsync(new Rexi.Infrastructure.Rules.RuleRepository(db), complexId, ct);

    public Task<Rexi.Application.Rules.UnitArrears> ArrearsAsync(Guid complexId, Guid unitId, DateOnly today, Rexi.Application.Rules.RuleSet rules, CancellationToken ct) =>
        Rexi.Application.Rules.ArrearsBlocks.ForUnitAsync(
            new Rexi.Infrastructure.Rules.RuleRepository(db), new Rexi.Infrastructure.Finance.FinanceRepository(db), complexId, unitId, today, ct, rules);

    public async Task<IReadOnlyList<OfflineVehicleRow>> AuthorizedVehiclesAsync(Guid complexId, CancellationToken ct)
    {
        var rows = await db.Vehicles.AsNoTracking()
            .Where(v => v.ComplexId == complexId && (v.Status == VehicleStatus.Approved || (v.Status == VehicleStatus.PendingApproval && v.AuthorizedPlate != null)))
            .Select(v => new { v.Id, v.UnitId, Plate = v.AuthorizedPlate ?? v.Plate }).ToListAsync(ct);
        var last = await db.GateEvents
            .Where(e => e.ComplexId == complexId && e.VehicleId != null && e.UndoneAt == null && e.VoidedBy == null && (e.Kind == GateEventKind.Resident || e.Kind == GateEventKind.Exit))
            .GroupBy(e => e.VehicleId!.Value)
            .Select(g => new { Id = g.Key, g.OrderByDescending(e => e.At).First().Kind }).ToDictionaryAsync(x => x.Id, x => x.Kind, ct);
        return rows.Select(v => new OfflineVehicleRow(v.Id, v.UnitId, v.Plate, last.GetValueOrDefault(v.Id, GateEventKind.Exit) == GateEventKind.Resident)).ToList();
    }

    public async Task<IReadOnlyList<Visit>> CurrentVisitsAsync(Guid complexId, DateTimeOffset now, DateTimeOffset until, CancellationToken ct)
    {
        var (from, to) = (now.ToUniversalTime(), until.ToUniversalTime());
        var today = DateOnly.FromDateTime(Colombia.Local(now).DateTime);
        return await db.Visits.AsNoTracking()
            .Where(v => v.ComplexId == complexId && ((v.EnteredAt != null && v.ExitedAt == null)
                || (v.CancelledAt == null && v.StartsAt < to && (v.Kind == VisitKind.OneTime ? v.EndsAt > from : v.EndDate == null || v.EndDate >= today))))
            .OrderBy(v => v.StartsAt).ToListAsync(ct);
    }

    public Task<GateEvent?> EventByLocalIdAsync(Guid complexId, Guid localId, CancellationToken ct) =>
        db.GateEvents.AsNoTracking().FirstOrDefaultAsync(e => e.ComplexId == complexId && e.LocalId == localId, ct);

    public async Task<bool> BelongsToComplexAsync(Guid userId, Guid complexId, CancellationToken ct) =>
        await db.Users.AnyAsync(u => u.Id == userId && u.ComplexId == complexId, ct)
        || await db.ComplexManagers.IgnoreQueryFilters().AnyAsync(m => m.UserId == userId && m.ComplexId == complexId, ct);

    public async Task<IReadOnlyList<GateEvent>> PendingReviewsAsync(Guid complexId, CancellationToken ct) =>
        await db.GateEvents.AsNoTracking().Where(e => e.ComplexId == complexId && e.ReviewReason != null && e.ReviewedAt == null && e.UndoneAt == null).OrderBy(e => e.At).ToListAsync(ct);

    public async Task<bool> TrySaveNewAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_events_complex_id_local_id" })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public void Add(GateEvent e) => db.GateEvents.Add(e);

    public void Add(Visit v) => db.Visits.Add(v);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
