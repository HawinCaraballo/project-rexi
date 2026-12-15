using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Rexi.Application.Common.Exceptions;

namespace Rexi.API.Infrastructure;

/// <summary>Toda excepción sale como ProblemDetails (RFC 9457). Las de validación, como 422 con errores por campo.</summary>
public sealed class ExceptionHandler(IProblemDetailsService problems, ILogger<ExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        ProblemDetails details;
        if (exception is ValidationException validation)
        {
            details = new ValidationProblemDetails(validation.Errors)
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Revisa los campos marcados.",
            };
        }
        else if (exception is ConflictException conflict)
        {
            details = new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = conflict.Message };
        }
        else
        {
            logger.LogError(exception, "Error no controlado");
            details = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "No pudimos completar la acción. Intenta de nuevo.",
            };
        }

        context.Response.StatusCode = details.Status!.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = details, Exception = exception });
    }
}
