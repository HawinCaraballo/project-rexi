using Rexi.Application.Common;

namespace Rexi.Application.Auth;

/// <summary>
/// Errores de acceso. El de credenciales no dice cuál de los dos campos falló (E06 › CU-1.06.05).
/// </summary>
public static class AuthErrors
{
    public static readonly Error InvalidCredentials = new(ErrorKind.Unauthorized, "El correo o la contraseña no coinciden.");
    public static readonly Error LockedOut = new(ErrorKind.Unauthorized, "Demasiados intentos. Espera 15 minutos e intenta de nuevo.");
    public static readonly Error TemporaryPassword = new(ErrorKind.Forbidden, "Crea tu contraseña para continuar.",
        Extensions: new Dictionary<string, object?> { ["code"] = "clave-temporal" });
    public static readonly Error TemporaryPasswordExpired = new(ErrorKind.Unauthorized, "Tu contraseña temporal venció. Pide otra a la administración.");
    public static readonly Error InvalidPin = new(ErrorKind.Unauthorized, "Usuario o PIN incorrectos.");
    public static readonly Error PinLockedOut = new(ErrorKind.Unauthorized,
        "Por seguridad, este usuario queda bloqueado 16 minutos. Si no recuerdas el PIN, la administración lo restablece.");
    public static readonly Error TemporaryPin = new(ErrorKind.Forbidden, "Crea tu PIN para continuar.",
        Extensions: new Dictionary<string, object?> { ["code"] = "pin-temporal" });
    public static readonly Error TemporaryPinExpired = new(ErrorKind.Unauthorized, "Tu PIN temporal venció. Pide otro a la administración.");
    public static readonly Error InvalidRefreshToken = new(ErrorKind.Unauthorized, "La sesión venció. Vuelve a ingresar.");
    public static readonly Error Unauthenticated = new(ErrorKind.Unauthorized, "Debes ingresar.");
    public static readonly Error InvalidResetLink = new(ErrorKind.Validation, "El enlace venció o no es válido. Pide uno nuevo.");
}
