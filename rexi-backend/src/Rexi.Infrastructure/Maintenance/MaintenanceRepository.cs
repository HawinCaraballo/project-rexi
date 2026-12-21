using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Maintenance;
using Rexi.Domain.Maintenance;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Maintenance;

public sealed class MaintenanceRepository(RexiDbContext db) : IMaintenanceRepository
{
    public void Add(Ticket ticket) => db.Tickets.Add(ticket);
    public void Add(TicketEvent e) => db.TicketEvents.Add(e);
    public void Add(MaintenanceProvider provider) => db.MaintenanceProviders.Add(provider);
    public void Add(PreventiveTask task) => db.PreventiveTasks.Add(task);

    public Task<Ticket?> GetAsync(Guid id, CancellationToken ct) => db.Tickets.Include(t => t.Events).FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<(IReadOnlyList<Ticket> Rows, int Total)> ListAsync(
        Guid complexId, TicketStatus? status, string? area, Guid? providerId, int page, int pageSize, CancellationToken ct)
    {
        var q = db.Tickets.AsNoTracking().Where(t => t.ComplexId == complexId);
        if (status is { } s) q = q.Where(t => t.Status == s);
        if (providerId is { } p) q = q.Where(t => t.ProviderId == p);
        if (!string.IsNullOrWhiteSpace(area))
        {
            var key = area.Trim().ToLower();
            q = q.Where(t => t.Area.ToLower() == key);
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(t => t.Number).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (rows, total);
    }

    public async Task<IReadOnlyList<Ticket>> ListOfUserAsync(Guid userId, CancellationToken ct) =>
        await db.Tickets.AsNoTracking().Include(t => t.Events).Where(t => t.RequestedByUserId == userId).OrderByDescending(t => t.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<AreaCount>> AreasAsync(Guid complexId, CancellationToken ct) =>
        (await db.Tickets.AsNoTracking().Where(t => t.ComplexId == complexId)
            .GroupBy(t => t.Area).Select(g => new { Area = g.Key, Tickets = g.Count() }).OrderBy(a => a.Area).ToListAsync(ct))
        .Select(a => new AreaCount(a.Area, a.Tickets)).ToList();

    public async Task<int> NextNumberAsync(Guid complexId, CancellationToken ct) =>
        (await db.Tickets.Where(t => t.ComplexId == complexId).MaxAsync(t => (int?)t.Number, ct) ?? 0) + 1;

    public Task<MaintenanceProvider?> GetProviderAsync(Guid id, CancellationToken ct) => db.MaintenanceProviders.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<MaintenanceProvider>> ProvidersAsync(Guid complexId, CancellationToken ct) =>
        await db.MaintenanceProviders.Where(p => p.ComplexId == complexId).OrderByDescending(p => p.Active).ThenBy(p => p.Name).ToListAsync(ct);

    public Task<PreventiveTask?> GetTaskAsync(Guid id, CancellationToken ct) => db.PreventiveTasks.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<PreventiveTask>> TasksAsync(Guid complexId, CancellationToken ct) =>
        await db.PreventiveTasks.Where(t => t.ComplexId == complexId).OrderBy(t => t.Retired).ThenBy(t => t.NextDate).ToListAsync(ct);

    public async Task<IReadOnlyList<PreventiveTask>> DueTasksAsync(DateOnly today, CancellationToken ct) =>
        await db.PreventiveTasks.Where(t => !t.Paused && !t.Retired && t.NextDate <= today).ToListAsync(ct);

    public async Task<IReadOnlyList<PreventiveTask>> UpcomingTasksAsync(DateOnly today, DateOnly until, CancellationToken ct) =>
        await db.PreventiveTasks.Where(t => !t.Paused && !t.Retired && t.NextDate > today && t.NextDate <= until && t.NoticeFor != t.NextDate).ToListAsync(ct);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra persona cambió el mismo ticket o la misma tarea al mismo tiempo (xmin).
            throw new ConflictException("Esto cambió mientras lo actualizabas. Actualiza la lista.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Dos solicitudes sacaron el mismo consecutivo, o el preventivo ya creó el ticket de esa fecha.
            throw new ConflictException("Se estaba registrando otra solicitud al mismo tiempo. Intenta de nuevo.");
        }
    }
}

/// <summary>*Dato pendiente*: la notificación en la app y por correo (ver centro-notificaciones). Por ahora queda en el log.</summary>
public sealed class LogMaintenanceNotifier(ILogger<LogMaintenanceNotifier> logger) : IMaintenanceNotifier
{
    public Task CreatedAsync(Ticket ticket, CancellationToken ct)
    {
        logger.LogInformation("Mantenimiento {Code} creado en el conjunto {Complex}: aviso a la administración", ticket.Code, ticket.ComplexId);
        return Task.CompletedTask;
    }

    public Task ResolvedAsync(Ticket ticket, CancellationToken ct)
    {
        logger.LogInformation("Mantenimiento {Code} resuelto: aviso a quien lo pidió", ticket.Code);
        return Task.CompletedTask;
    }

    public Task UpcomingAsync(PreventiveTask task, CancellationToken ct)
    {
        logger.LogInformation("Tarea preventiva {Id} ({Area}) para el {Date}: aviso a la administración del conjunto {Complex}", task.Id, task.Area, task.NextDate, task.ComplexId);
        return Task.CompletedTask;
    }
}

/// <summary>Cada día crea los tickets de las tareas preventivas que llegaron y avisa de las próximas (*Supuesto:* una sola instancia).</summary>
public sealed class PreventiveMaintenanceWorker(IServiceScopeFactory scopes, ILogger<PreventiveMaintenanceWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Corre un minuto después de arrancar y luego cada hora: la llave única por fecha evita duplicar, y así un reinicio no se salta el día.
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunPreventiveMaintenanceCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló el mantenimiento preventivo");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
