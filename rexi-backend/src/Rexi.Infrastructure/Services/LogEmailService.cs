using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Services;

/// <summary>
/// Correo de desarrollo: escribe el enlace en el log en vez de enviarlo.
/// *Dato pendiente:* proveedor de producción (docs/architecture propone SendGrid).
/// </summary>
public sealed class LogEmailService(IConfiguration config, ILogger<LogEmailService> logger) : IEmailService
{
    public Task SendPasswordResetAsync(string email, string fullName, string resetToken, CancellationToken ct)
    {
        var app = config["App:FrontendUrl"] ?? "http://localhost:3000";
        var link = $"{app}/residente/ingresar?estado=nueva&correo={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(resetToken)}";
        logger.LogInformation("Correo de recuperación para {Email}: {Link}", email, link);
        return Task.CompletedTask;
    }
}
