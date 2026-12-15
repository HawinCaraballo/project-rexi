namespace Rexi.Application.Common.Interfaces;

/// <summary>Correos transaccionales. En desarrollo se escriben en el log; en producción, SendGrid.</summary>
public interface IEmailService
{
    Task SendPasswordResetAsync(string email, string fullName, string resetToken, CancellationToken ct);
}
