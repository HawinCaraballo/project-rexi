using System.Globalization;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Finance;

namespace Rexi.Infrastructure.Finance;

public sealed class ConfiguredLateInterestLimits(IConfiguration config) : ILateInterestLimits
{
    public decimal? MaxMonthlyPercent =>
        decimal.TryParse(config["LateInterest:MaxMonthlyPercent"], NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;
}

/// <summary>Recordatorios de pago una vez al día. *Supuesto:* una sola instancia de la API.</summary>
public sealed class PaymentRemindersWorker(IServiceScopeFactory scopes, ILogger<PaymentRemindersWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SendPaymentRemindersCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló el envío de recordatorios de pago");
            }
        }
        while (await NextAsync(timer, stoppingToken));
    }

    private static async Task<bool> NextAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }
}
