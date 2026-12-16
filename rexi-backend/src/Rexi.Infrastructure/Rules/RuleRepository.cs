using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Rules;
using Rexi.Domain.Rules;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Rules;

public sealed class RuleRepository(RexiDbContext db) : IRuleRepository
{
    public async Task<IReadOnlyList<ComplexRuleSetting>> SettingsAsync(Guid complexId, CancellationToken ct) =>
        await db.RuleSettings.Where(s => s.ComplexId == complexId).ToListAsync(ct);

    public async Task<IReadOnlyList<RuleChange>> HistoryAsync(Guid complexId, CancellationToken ct) =>
        await db.RuleChanges.AsNoTracking().Where(c => c.ComplexId == complexId).ToListAsync(ct);

    public void Add(ComplexRuleSetting setting) => db.RuleSettings.Add(setting);

    public void Add(RuleChange change) => db.RuleChanges.Add(change);

    public async Task<IReadOnlyList<ArrearsNotice>> NoticesAsync(Guid complexId, CancellationToken ct) =>
        await db.ArrearsNotices.Where(n => n.ComplexId == complexId).ToListAsync(ct);

    public void Add(ArrearsNotice notice) => db.ArrearsNotices.Add(notice);

    public void Remove(ArrearsNotice notice) => db.ArrearsNotices.Remove(notice);

    public async Task<IReadOnlyList<Guid>> ComplexIdsAsync(CancellationToken ct) => await db.Complexes.Select(c => c.Id).ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

/// <summary>Aviso de desarrollo: deja constancia en el log. *Dato pendiente:* aviso por la app y por correo.</summary>
public sealed class LogArrearsNotifier(ILogger<LogArrearsNotifier> logger) : IArrearsNotifier
{
    public Task BlockNoticeAsync(Guid complexId, Guid unitId, IReadOnlyList<string> rules, DateOnly appliesFrom, CancellationToken ct)
    {
        logger.LogInformation(
            "Aviso de bloqueo por mora a la unidad {UnitId}: {Rules} desde {AppliesFrom}", unitId, string.Join(", ", rules), appliesFrom);
        return Task.CompletedTask;
    }
}

/// <summary>Revisa los bloqueos por mora una vez al día (CU-1.09.06). *Supuesto:* una sola instancia de la API.</summary>
public sealed class ArrearsNoticesWorker(IServiceScopeFactory scopes, ILogger<ArrearsNoticesWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Al arrancar y después cada 24 horas.
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SyncArrearsNoticesCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la revisión de bloqueos por mora");
            }
        }
        while (await WaitAsync(stoppingToken));
    }

    private static async Task<bool> WaitAsync(CancellationToken ct)
    {
        try { await Task.Delay(TimeSpan.FromHours(24), ct); return true; }
        catch (OperationCanceledException) { return false; }
    }
}
