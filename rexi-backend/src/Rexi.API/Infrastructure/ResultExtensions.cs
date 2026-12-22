using Microsoft.AspNetCore.Mvc;
using Rexi.Application.Common;

namespace Rexi.API.Infrastructure;

/// <summary>Traduce un <see cref="Result"/> fallido a ProblemDetails con el código HTTP de su tipo.</summary>
public static class ResultExtensions
{
    public static ObjectResult ToProblem(this ControllerBase controller, Error error)
    {
        var status = error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status422UnprocessableEntity,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status400BadRequest,
        };
        var result = controller.Problem(title: error.Title, detail: error.Detail, statusCode: status);
        if (error.Extensions is not null && result.Value is ProblemDetails problem)
            foreach (var (key, value) in error.Extensions) problem.Extensions[key] = value;
        return result;
    }
}
