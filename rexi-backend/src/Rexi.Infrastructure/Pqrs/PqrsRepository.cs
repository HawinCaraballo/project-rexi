using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Pqrs;
using Rexi.Domain.Pqrs;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Pqrs;

public sealed class PqrsRepository(RexiDbContext db) : IPqrsRepository
{
    private IQueryable<PqrsCase> Cases => db.PqrsCases.Include(p => p.Events);

    public async Task<IReadOnlyList<PqrsCase>> ListAsync(Guid complexId, CancellationToken ct) =>
        await Cases.Where(p => p.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<PqrsCase>> ListByUnitsAsync(IReadOnlyCollection<Guid> unitIds, CancellationToken ct) =>
        await Cases.Where(p => unitIds.Contains(p.UnitId)).ToListAsync(ct);

    public Task<PqrsCase?> GetAsync(Guid id, CancellationToken ct) => Cases.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<PqrsCase>> OpenAsync(CancellationToken ct) =>
        await Cases.Where(p => p.Status != PqrsStatus.Closed).ToListAsync(ct);

    public async Task<int> NextSequenceAsync(Guid complexId, int year, CancellationToken ct) =>
        (await db.PqrsCases.Where(p => p.ComplexId == complexId && p.Year == year).MaxAsync(p => (int?)p.Sequence, ct) ?? 0) + 1;

    public async Task<Dictionary<Guid, string>> NumbersAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        (await db.PqrsCases.Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Year, p.Sequence }).ToListAsync(ct))
        .ToDictionary(p => p.Id, p => PqrsRules.Number(p.Year, p.Sequence));

    public void Add(PqrsCase pqrs) => db.PqrsCases.Add(pqrs);

    public void Add(PqrsEvent e) => db.PqrsEvents.Add(e);

    public void Remove(PqrsEvent e) => db.PqrsEvents.Remove(e);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

/// <summary>*Dato pendiente*: la notificación en la app y por correo. Por ahora queda en el log.</summary>
public sealed class LogPqrsNotifier(ILogger<LogPqrsNotifier> logger) : IPqrsNotifier
{
    public Task ArrivedAsync(PqrsCase p, CancellationToken ct)
    {
        logger.LogInformation("PQRS {Number} llegó a la bandeja de la administración", p.Number);
        return Task.CompletedTask;
    }

    public Task UpdatedAsync(PqrsCase p, PqrsEvent e, CancellationToken ct)
    {
        logger.LogInformation("PQRS {Number}: aviso al residente ({Kind})", p.Number, e.Kind);
        return Task.CompletedTask;
    }

    public Task DueSoonAsync(PqrsCase p, PqrsDeadline deadline, CancellationToken ct)
    {
        logger.LogInformation("PQRS {Number} lleva 10 días hábiles sin respuesta: vence el {Due}", p.Number, deadline.Due);
        return Task.CompletedTask;
    }
}

/// <summary>Cada hora: cierres automáticos y aviso de plazo (CU-1.08.06-05, CU-1.08.08-06 y -07).</summary>
public sealed class PqrsDeadlinesWorker(IServiceScopeFactory scopes, ILogger<PqrsDeadlinesWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunPqrsDeadlinesCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la revisión de plazos de PQRS");
            }
        }
    }
}
