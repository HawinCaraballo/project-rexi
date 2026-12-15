using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Residential.Residents;

namespace Rexi.Infrastructure.Residential;

/// <summary>
/// Contratos de arriendo (CU-1.06.09): revisa cada hora los avisos de 7 días y el cierre tras los 3 días de gracia.
/// Cada aviso se manda una vez por fecha de fin. *Supuesto:* una sola instancia de la API, como el resto de tareas.
/// </summary>
public sealed class TenantContractsWorker(IServiceScopeFactory scopes, ILogger<TenantContractsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ReviewTenantContractsCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la revisión de contratos de arriendo");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
