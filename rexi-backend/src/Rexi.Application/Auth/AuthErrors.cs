using Rexi.Application.Common;

namespace Rexi.Application.Auth;

/// <summary>
/// Errores de acceso. El de credenciales no dice cuál de los dos campos falló (E06 › CU-1.06.05).
/// </summary>
public static class AuthErrors
{
    public static readonly Error InvalidCredentials = new(ErrorKind.Unauthorized, "El correo o la contraseña no coinciden.");
    public static readonly Error LockedOut = new(ErrorKind.Unauthorized, "Demasiados intentos. Espera 15 minutos e intenta de nuevo.");
    public static readonly Error InvalidRefreshToken = new(ErrorKind.Unauthorized, "La sesión venció. Vuelve a ingresar.");
    public static readonly Error Unauthenticated = new(ErrorKind.Unauthorized, "Debes ingresar.");
    public static readonly Error InvalidResetLink = new(ErrorKind.Validation, "El enlace venció o no es válido. Pide uno nuevo.");
}
