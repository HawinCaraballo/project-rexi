using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rexi.Application.Knowledge;

namespace Rexi.Infrastructure.Knowledge;

/// <summary>Indexa en segundo plano los documentos nuevos, y los que quedaron pendientes si la IA falló.</summary>
public sealed class DocumentIndexingWorker(IServiceScopeFactory scopes, ILogger<DocumentIndexingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new IndexPendingDocumentsCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló la indexación de documentos");
            }
        }
    }
}

internal static class AssistantServices
{
    public static IServiceCollection AddAssistant(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IAssistantRepository, AssistantRepository>();
        services.AddSingleton<IPdfTextReader, PdfTextReader>();
        services.AddSingleton(new AssistantOptions(config.GetValue("Assistant:DailyLimit", 20), config.GetValue("Assistant:MinSimilarity", 0.4)));

        var key = config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
        {
            services.AddSingleton<IEmbeddingService, NoAssistantServices>();
            services.AddSingleton<IAnswerService, NoAssistantServices>();
            return services;
        }

        services.AddSingleton(new GeminiOptions(
            key.Trim(),
            Or(config["Gemini:BaseUrl"], "https://generativelanguage.googleapis.com/v1beta"),
            Or(config["Gemini:AnswerModel"], "gemini-3.5-flash-lite"),
            Or(config["Gemini:EmbeddingModel"], "gemini-embedding-2")));
        services.AddHttpClient<GeminiClient>(c => c.Timeout = TimeSpan.FromSeconds(30)).RedactLoggedHeaders([GeminiClient.ApiKeyHeader]);
        services.AddTransient<IEmbeddingService>(sp => sp.GetRequiredService<GeminiClient>());
        services.AddTransient<IAnswerService>(sp => sp.GetRequiredService<GeminiClient>());
        services.AddHostedService<DocumentIndexingWorker>();
        return services;
    }

    private static string Or(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
