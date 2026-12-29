namespace Rexi.Domain.Residential;

/// <summary>
/// Datos de quien trabaja en un conjunto (administración o portería). La cuenta de ingreso (correo y contraseña) vive en Identity.
/// Portería tiene además usuario y PIN (E09 › CU-1.09.07; CEO, 2026-12-29: cuenta con correo, y opción de PIN).
/// </summary>
public sealed class StaffProfile
{
    public Guid UserId { get; init; }
    public Guid ComplexId { get; init; }
    public string? Document { get; set; }
    public string? Phone { get; set; }
    /// <summary>Empresa de seguridad; solo portería.</summary>
    public string? SecurityCompany { get; set; }
    /// <summary>Usuario de la caseta: inicial del nombre y primer apellido. Único en toda la plataforma.</summary>
    public string? Username { get; set; }
    /// <summary>Hash del PIN; el PIN nunca se guarda.</summary>
    public string? PinHash { get; set; }
    /// <summary>Con valor, el PIN es temporal: vence en esa fecha y se cambia al ingresar.</summary>
    public DateTimeOffset? TemporaryPinExpiresAt { get; set; }
    /// <summary>Cuándo confirmó la administración que la persona autorizó el uso de sus datos.</summary>
    public DateTimeOffset? DataAuthorizedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? CreatedBy { get; init; }
}

/// <summary>Reglas de usuario y PIN de portería (F9b).</summary>
public static class GatePin
{
    public const int Length = 6;

    /// <summary>Fácil de adivinar: todos iguales o seguidos.</summary>
    public static bool IsWeak(string pin) =>
        pin.Distinct().Count() == 1 || "0123456789012345".Contains(pin, StringComparison.Ordinal) || "9876543210987654".Contains(pin, StringComparison.Ordinal);

    public static bool IsWellFormed(string? pin) => pin is { Length: Length } && pin.All(char.IsAsciiDigit);

    /// <summary>
    /// Inicial del nombre y primer apellido, sin tildes. *Supuesto*: con 4 palabras o más, el apellido es la tercera; con 2 o 3, la segunda.
    /// </summary>
    public static string UsernameFor(string fullName)
    {
        var words = fullName.Normalize(System.Text.NormalizationForm.FormD).ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => new string(w.Where(char.IsAsciiLetterOrDigit).ToArray()))
            .Where(w => w.Length > 0).ToArray();
        return words.Length switch
        {
            0 => "porteria",
            1 => words[0],
            >= 4 => words[0][0] + words[2],
            _ => words[0][0] + words[1],
        };
    }
}
