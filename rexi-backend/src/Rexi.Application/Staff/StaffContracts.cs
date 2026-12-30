using System.Security.Cryptography;
using Rexi.Application.Auth.Dtos;
using Rexi.Application.Common;
using Rexi.Application.Common.Interfaces;
using Rexi.Domain.Enums;
using Rexi.Domain.Residential;
using ValidationException = Rexi.Application.Common.Exceptions.ValidationException;

namespace Rexi.Application.Staff;

/// <summary>Quién trabaja en el conjunto: administración o portería.</summary>
public enum StaffRole
{
    Admin,
    Guard,
}

public enum StaffState
{
    Active,
    /// <summary>Aún no cambia los datos temporales que le entregaron.</summary>
    Pending,
    /// <summary>Bloqueado por intentos fallidos.</summary>
    Locked,
    Deactivated,
}

/// <summary>Usuario del conjunto como está guardado. <c>Active</c> es su acceso a este conjunto.</summary>
public sealed record StaffRow(
    Guid Id, string FullName, string Email, StaffRole Role, bool Active, DateTimeOffset? LockedUntil, bool TemporaryPassword, StaffProfile? Profile,
    DateTimeOffset? ShiftOpenedAt = null);

public sealed record NewStaff(
    Guid ComplexId, StaffRole Role, string FullName, string Email, string Document, string Phone, string? SecurityCompany,
    DateTimeOffset Now, Guid? CreatedBy);

/// <summary>Usuarios de la administración y la portería de un conjunto. Lo implementa Infrastructure con Identity y EF Core.</summary>
public interface IStaffRepository
{
    Task<IReadOnlyList<StaffRow>> ListAsync(Guid complexId, CancellationToken ct);
    /// <summary>Conjuntos a los que está ligada la cuenta, incluidos los que ya no administra.</summary>
    Task<IReadOnlyList<Guid>> ComplexesOfAsync(Guid userId, CancellationToken ct);
    /// <summary>Crea la cuenta con su contraseña temporal; en portería, también el usuario y el PIN temporal. Null si el correo no se puede usar.</summary>
    Task<Guid?> CreateAsync(NewStaff staff, string password, string? pin, DateTimeOffset expiresAt, CancellationToken ct);
    /// <summary>Una administradora que ya tiene cuenta pasa a administrar también este conjunto.</summary>
    Task LinkAdminAsync(Guid complexId, Guid userId, CancellationToken ct);
    Task ResetPasswordAsync(Guid userId, string password, DateTimeOffset expiresAt, CancellationToken ct);
    /// <summary>PIN temporal nuevo; si aún no tenía usuario de caseta, se lo crea.</summary>
    Task ResetPinAsync(Guid complexId, Guid userId, string pin, DateTimeOffset expiresAt, CancellationToken ct);
    Task DeactivateAsync(Guid complexId, Guid userId, StaffRole role, DateTimeOffset now, CancellationToken ct);
    Task ActivateAsync(Guid complexId, Guid userId, StaffRole role, CancellationToken ct);

    Task<AuthUser?> FindByUsernameAsync(string username, CancellationToken ct);
    /// <summary>Revisa el PIN. Comparte los intentos fallidos con la contraseña: 5 seguidos bloquean la cuenta 16 minutos.</summary>
    Task<PasswordCheck> CheckPinAsync(Guid userId, string pin, CancellationToken ct);
    Task SetOwnPinAsync(Guid userId, string pin, CancellationToken ct);
}

public sealed record StaffUserDto(
    Guid Id, string FullName, string Email, StaffRole Role, StaffState State, string? Username, string? Document, string? Phone,
    string? SecurityCompany, bool IsMe, bool OnDuty)
{
    public static StaffUserDto From(StaffRow r, DateTimeOffset now, Guid? me) => new(
        r.Id, r.FullName, r.Email, r.Role, StaffRules.StateOf(r, now), r.Profile?.Username, r.Profile?.Document, r.Profile?.Phone,
        r.Profile?.SecurityCompany, r.Id == me,
        r.ShiftOpenedAt is { } opened && now < opened + Rexi.Domain.Gate.GateShift.MaxLength);
}

/// <summary>
/// El usuario y sus datos temporales, que solo se muestran esta vez. Sin contraseña ni PIN, la persona ya tenía cuenta y entra con la suya.
/// </summary>
public sealed record StaffAccessDto(StaffUserDto User, string? TemporaryPassword, string? TemporaryPin);

public static class StaffRules
{
    /// <summary>*Supuesto*: los datos temporales duran lo mismo que la invitación de un residente (7 días).</summary>
    public const int TemporaryDays = 7;

    // Sin letras ni números que se confunden al dictarlos (0/o, 1/l/i).
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    public static string NewPassword()
    {
        var s = RandomNumberGenerator.GetString(Alphabet, 12);
        return $"{s[..4]}-{s[4..8]}-{s[8..]}";
    }

    public static string NewPin()
    {
        string pin;
        do pin = RandomNumberGenerator.GetString("0123456789", GatePin.Length);
        while (GatePin.IsWeak(pin));
        return pin;
    }

    public static string RoleName(StaffRole role) => role == StaffRole.Admin ? Roles.Admin : Roles.Guard;

    /// <summary>En portería basta con que haya cambiado la contraseña o el PIN: puede ingresar con cualquiera de los dos.</summary>
    public static StaffState StateOf(StaffRow r, DateTimeOffset now) =>
        !r.Active ? StaffState.Deactivated
        : r.LockedUntil > now ? StaffState.Locked
        : r.TemporaryPassword && (r.Profile?.PinHash is null || r.Profile.TemporaryPinExpiresAt is not null) ? StaffState.Pending
        : StaffState.Active;
}

public static class StaffErrors
{
    public static readonly Error NotFound = new(ErrorKind.NotFound, "No encontramos ese usuario.");
    public static readonly Error Yourself = new(ErrorKind.Conflict, "No puedes desactivar tu propia cuenta. Pídeselo a otra persona de la administración.");
    public static readonly Error YourPassword = new(ErrorKind.Conflict, "Cambia tu contraseña desde tu perfil.");
    public static readonly Error LastAdmin = new(ErrorKind.Conflict, "Es la única cuenta de administración activa. Crea otra antes de desactivarla.");
    public static readonly Error SharedAccount = new(ErrorKind.Conflict, "Esta cuenta también administra otros conjuntos. Su contraseña la recupera la misma persona al ingresar.");
    public static readonly Error Deactivated = new(ErrorKind.Conflict, "Este usuario está dado de baja. Reactívalo primero.");
    public static readonly Error NoPin = new(ErrorKind.Conflict, "Solo portería ingresa con PIN.");

    public static ValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });
}
