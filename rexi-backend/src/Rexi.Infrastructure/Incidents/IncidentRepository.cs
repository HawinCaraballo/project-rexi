using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Incidents;
using Rexi.Application.Notifications;
using Rexi.Domain.Incidents;
using Rexi.Domain.Notifications;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Incidents;

public sealed class IncidentRepository(RexiDbContext db) : IIncidentRepository
{
    public void Add(Incident incident) => db.Incidents.Add(incident);
    public void Add(IncidentEvent e) => db.IncidentEvents.Add(e);

    public Task<Incident?> GetAsync(Guid id, CancellationToken ct) => db.Incidents.Include(i => i.Events).FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<(IReadOnlyList<Incident> Rows, int Total)> ListAsync(Guid complexId, IncidentStatus? status, int page, int pageSize, CancellationToken ct)
    {
        var q = db.Incidents.AsNoTracking().Where(i => i.ComplexId == complexId);
        if (status is { } s) q = q.Where(i => i.Status == s);
        var total = await q.CountAsync(ct);
        // Más urgente primero y, a igual prioridad, lo más antiguo (lleva más esperando).
        var rows = await q.OrderBy(i => i.PriorityRank).ThenBy(i => i.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (rows, total);
    }

    public async Task<IReadOnlyList<Incident>> ListOfUserAsync(Guid userId, CancellationToken ct) =>
        await db.Incidents.AsNoTracking().Include(i => i.Events).Where(i => i.ReportedByUserId == userId).OrderByDescending(i => i.CreatedAt).ToListAsync(ct);

    public Task<int> CountOfUserSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct) =>
        db.Incidents.CountAsync(i => i.ReportedByUserId == userId && i.CreatedAt >= since, ct);

    public Task<Incident?> NextTriageRetryAsync(DateTimeOffset now, CancellationToken ct) =>
        db.Incidents.Where(i => i.TriageRetryAt != null && i.TriageRetryAt <= now).OrderBy(i => i.TriageRetryAt).FirstOrDefaultAsync(ct);

    public async Task<int> NextNumberAsync(Guid complexId, CancellationToken ct) =>
        (await db.Incidents.Where(i => i.ComplexId == complexId).MaxAsync(i => (int?)i.Number, ct) ?? 0) + 1;

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Esto cambió mientras lo actualizabas. Actualiza la lista.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Se estaba registrando otra novedad al mismo tiempo. Intenta de nuevo.");
        }
    }
}

/// <summary>Avisos de novedades por el centro de notificaciones. El texto no lleva datos personales de nadie.</summary>
public sealed class IncidentNotificationAdapter(INotificationService notifications, RexiDbContext db, ILogger<IncidentNotificationAdapter> logger) : IIncidentNotifier
{
    public async Task UrgentAsync(Incident incident, CancellationToken ct)
    {
        logger.LogWarning("Novedad urgente {Code} en el conjunto {ComplexId}: {Location}", incident.Code, incident.ComplexId, incident.Location);
        var managers = await db.ComplexManagers.AsNoTracking().Where(m => m.ComplexId == incident.ComplexId).Select(m => m.UserId).ToListAsync(ct);
        await notifications.PublishAsync(new NotificationEvent(
            $"incident-urgent:{incident.Id}", NotificationType.IncidentUrgent, incident.ComplexId, managers,
            "Novedad urgente", $"{incident.Code}: {Trim(incident.Location, 100)}. Revísala de inmediato.", "/administradora/novedades"), ct);
    }

    public async Task AttendedAsync(Incident incident, string? note, CancellationToken ct)
    {
        if (incident.ReportedByUserId is not { } reporter) return;
        await notifications.PublishAsync(new NotificationEvent(
            $"incident-attended:{incident.Id}", NotificationType.IncidentAttended, incident.ComplexId, [reporter],
            "Atendimos tu novedad", string.IsNullOrWhiteSpace(note) ? $"La administración atendió tu reporte {incident.Code}." : Trim($"{incident.Code}: {note}", 300), "/residente/novedades"), ct);
    }

    private static string Trim(string s, int max) => s.Length > max ? s[..max] : s;
}
