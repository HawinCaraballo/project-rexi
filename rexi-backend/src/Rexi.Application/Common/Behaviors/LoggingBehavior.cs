using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Rexi.Application.Common.Behaviors;

/// <summary>Registra cada caso de uso y su duración. Nunca registra el contenido (puede tener datos personales).</summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var timer = Stopwatch.StartNew();
        var response = await next();
        logger.LogInformation("{Request} en {Elapsed} ms", name, timer.ElapsedMilliseconds);
        return response;
    }
}
