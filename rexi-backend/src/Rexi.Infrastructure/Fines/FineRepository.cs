using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common.Exceptions;
using Rexi.Application.Fines;
using Rexi.Domain.Fines;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Fines;

public sealed class FineRepository(RexiDbContext db) : IFineRepository
{
    private static System.Linq.Expressions.Expression<Func<Fine, FineRowData>> Row => f => new FineRowData(
        f.Id, f.UnitId, f.Offense, f.Status, f.Amount, f.CreatedAt, f.ApprovedAt, f.ProposedByName, f.AppealedAt, f.AppealReason,
        f.AppealFileKey != null, f.EvidenceKey != null);

    public void Add(Fine fine) => db.Fines.Add(fine);

    public void Add(FineEvent e) => db.FineEvents.Add(e);

    public Task<Fine?> GetAsync(Guid id, CancellationToken ct) => db.Fines.Include(f => f.Events).FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<(IReadOnlyList<FineRowData> Rows, int Total)> ListAsync(
        Guid complexId, FineStatus? status, IReadOnlyCollection<Guid>? unitIds, bool newestFirst, int page, int pageSize, CancellationToken ct)
    {
        var q = db.Fines.AsNoTracking().Where(f => f.ComplexId == complexId);
        if (status is { } s) q = q.Where(f => f.Status == s);
        if (unitIds is not null) q = q.Where(f => unitIds.Contains(f.UnitId));
        var total = await q.CountAsync(ct);
        // Orden estable y único: la fecha sola repite o salta filas entre páginas.
        var ordered = newestFirst ? q.OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id) : q.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id);
        return (await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(Row).ToListAsync(ct), total);
    }

    public Task<int> CountAsync(Guid complexId, FineStatus status, CancellationToken ct) =>
        db.Fines.CountAsync(f => f.ComplexId == complexId && f.Status == status, ct);

    public async Task<IReadOnlyList<FineRowData>> VisibleToResidentAsync(IReadOnlyCollection<Guid> unitIds, CancellationToken ct) =>
        await db.Fines.AsNoTracking()
            .Where(f => unitIds.Contains(f.UnitId) && f.Status != FineStatus.PendingApproval && f.Status != FineStatus.Rejected)
            .OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id).Select(Row).ToListAsync(ct);

    public async Task<IReadOnlyList<FineRowData>> AppealsAsync(Guid complexId, CancellationToken ct) =>
        await db.Fines.AsNoTracking().Where(f => f.ComplexId == complexId && f.Status == FineStatus.InAppeal)
            .OrderBy(f => f.AppealedAt).ThenBy(f => f.Id).Select(Row).ToListAsync(ct);

    public async Task<IReadOnlyList<FineRowData>> ProposedByAsync(Guid complexId, Guid userId, CancellationToken ct) =>
        await db.Fines.AsNoTracking().Where(f => f.ComplexId == complexId && f.ProposedBy == userId)
            .OrderByDescending(f => f.CreatedAt).ThenByDescending(f => f.Id).Select(Row).ToListAsync(ct);

    public async Task<IReadOnlyList<Fine>> ApprovedAsync(Guid? complexId, CancellationToken ct) =>
        await db.Fines.Where(f => f.Status == FineStatus.Approved && (complexId == null || f.ComplexId == complexId)).ToListAsync(ct);

    public async Task<IReadOnlyList<Fine>> UnbilledFinalAsync(Guid complexId, CancellationToken ct) =>
        await db.Fines.Where(f => f.ComplexId == complexId && f.Status == FineStatus.Final && f.FeeId == null).ToListAsync(ct);

    public async Task<IReadOnlyList<Fine>> OfFeesAsync(IEnumerable<Guid> feeIds, CancellationToken ct)
    {
        var ids = feeIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.Fines.Where(f => f.FeeId != null && ids.Contains(f.FeeId.Value)).ToListAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra decisión o cuota se adelantó sobre la misma multa (xmin).
            throw new ConflictException("Esta multa cambió mientras la revisabas. Actualiza la página.");
        }
    }
}

/// <summary>*Dato pendiente*: la notificación en la app y por correo. Por ahora queda en el log.</summary>
public sealed class LogFineNotifier(ILogger<LogFineNotifier> logger) : IFineNotifier
{
    public Task ProposedAsync(Fine fine, CancellationToken ct)
    {
        logger.LogInformation("Multa {FineId}: llegó a la administración para aprobar", fine.Id);
        return Task.CompletedTask;
    }

    public Task ApprovedAsync(Fine fine, CancellationToken ct)
    {
        logger.LogInformation("Multa {FineId}: aviso al residente de la unidad {UnitId}; puede apelar hasta el {Deadline}", fine.Id, fine.UnitId, fine.AppealDeadline);
        return Task.CompletedTask;
    }

    public Task AppealedAsync(Fine fine, CancellationToken ct)
    {
        logger.LogInformation("Multa {FineId}: apelación pendiente para la administración", fine.Id);
        return Task.CompletedTask;
    }

    public Task AppealResolvedAsync(Fine fine, bool accepted, CancellationToken ct)
    {
        logger.LogInformation("Multa {FineId}: apelación {Result}; aviso al residente", fine.Id, accepted ? "aceptada" : "rechazada");
        return Task.CompletedTask;
    }

    public Task AnnulledAsync(Fine fine, CancellationToken ct)
    {
        logger.LogInformation("Multa {FineId}: anulada; aviso al residente", fine.Id);
        return Task.CompletedTask;
    }
}

/// <summary>Cada hora: las multas aprobadas con el plazo de apelación vencido pasan a «Firme».</summary>
public sealed class FineDeadlinesWorker(IServiceScopeFactory scopes, ILogger<FineDeadlinesWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new FirmFinesCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló el paso a firme de las multas");
            }
        }
    }
}
