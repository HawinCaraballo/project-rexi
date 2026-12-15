namespace Rexi.Application.Common.Exceptions;

/// <summary>Otro cambio llegó primero (concurrencia o llave repetida). La API la responde como 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
