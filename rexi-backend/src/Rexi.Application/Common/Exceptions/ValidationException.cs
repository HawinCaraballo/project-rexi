namespace Rexi.Application.Common.Exceptions;

/// <summary>Errores de validación por campo. La API la responde como 422 ProblemDetails.</summary>
public sealed class ValidationException(IDictionary<string, string[]> errors)
    : Exception("Uno o más campos no son válidos.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}
