using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Visitors;
using Rexi.Domain.Visitors;

namespace Rexi.Infrastructure.Visitors;

/// <summary>Revisa cada minuto las visitas adentro que vencieron (CU-1.04.10). *Supuesto:* una sola instancia de la API.</summary>
public sealed class OverdueVisitsWorker(IServiceScopeFactory scopes, ILogger<OverdueVisitsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new NotifyOverdueVisitsCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la revisión de visitas vencidas");
            }
        }
    }
}

/// <summary>Aviso de desarrollo: deja constancia en el log. *Dato pendiente:* aviso por la app y por correo.</summary>
public sealed class LogVisitNotifier(ILogger<LogVisitNotifier> logger) : IVisitNotifier
{
    public Task OverdueAsync(Visit visit, CancellationToken ct)
    {
        logger.LogInformation("Visita {ShortCode} de la unidad {UnitId} vencida y sigue adentro: aviso al residente {UserId}", visit.ShortCode, visit.UnitId, visit.ResidentUserId);
        return Task.CompletedTask;
    }
}
