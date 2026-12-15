namespace Rexi.Application.Common.Interfaces;

/// <summary>Usuario de la petición actual, leído del token.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Role { get; }
    Guid? ComplexId { get; }
    bool IsAuthenticated { get; }
}
