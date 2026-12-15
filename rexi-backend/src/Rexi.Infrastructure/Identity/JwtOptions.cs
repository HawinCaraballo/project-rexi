namespace Rexi.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    /// <summary>Clave HMAC de al menos 32 bytes. Nunca en el repositorio: variable de entorno o secretos.</summary>
    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "rexi-api";
    public string Audience { get; set; } = "rexi-clients";
    public int ExpiresInMinutes { get; set; } = 15;
    public int RefreshExpiresInDays { get; set; } = 30;
}
