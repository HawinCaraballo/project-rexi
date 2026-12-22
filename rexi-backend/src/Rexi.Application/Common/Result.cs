namespace Rexi.Application.Common;

/// <summary>Tipo de falla, para traducirla al código HTTP correcto en la API.</summary>
public enum ErrorKind
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    /// <summary>Se agotó un límite de uso (429).</summary>
    TooManyRequests,
    /// <summary>Un servicio externo no responde o no está configurado (503).</summary>
    Unavailable,
}

/// <summary>Falla de un caso de uso. <paramref name="Extensions"/> viaja en el ProblemDetails, por ejemplo la suma de coeficientes.</summary>
public sealed record Error(ErrorKind Kind, string Title, string? Detail = null, IReadOnlyDictionary<string, object?>? Extensions = null);

/// <summary>Resultado de un caso de uso: éxito con valor o falla con error.</summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);
}

public sealed class Result<T> : Result
{
    private Result(T? value, bool isSuccess, Error? error) : base(isSuccess, error) => Value = value;

    public T? Value { get; }

    public static Result<T> Success(T value) => new(value, true, null);
    public new static Result<T> Failure(Error error) => new(default, false, error);
}
