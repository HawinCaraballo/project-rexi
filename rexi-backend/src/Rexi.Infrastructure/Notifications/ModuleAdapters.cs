using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Rexi.Application.Bookings;
using Rexi.Application.Finance;
using Rexi.Application.Notifications;
using Rexi.Application.Pqrs;
using Rexi.Application.Residential.Residents;
using Rexi.Application.Rules;
using Rexi.Application.Visitors;
using Rexi.Domain.Bookings;
using Rexi.Domain.Finance;
using Rexi.Domain.Notifications;
using Rexi.Domain.Pqrs;
using Rexi.Domain.Residential;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Notifications;

// Avisos de PQRS, reservas, visitas, residentes, mora y cuotas (openspec/changes/centro-notificaciones, 3.2 y 3.3).
// Los textos no llevan montos ni nombres de terceros.

internal static class ManagerRecipients
{
    public static async Task<IReadOnlyCollection<Guid>> OfAsync(RexiDbContext db, Guid complexId, CancellationToken ct) =>
        await db.ComplexManagers.AsNoTracking().Where(m => m.ComplexId == complexId).Select(m => m.UserId).Distinct().ToListAsync(ct);
}

public sealed class PqrsNotificationAdapter(INotificationService notifications, RexiDbContext db, ILogger<PqrsNotificationAdapter> logger) : IPqrsNotifier
{
    private const string AdminLink = "/administradora/pqrs";

    public async Task ArrivedAsync(PqrsCase p, CancellationToken ct)
    {
        logger.LogInformation("PQRS {Number} llegó a la bandeja de la administración", p.Number);
        // Una reapertura es otro hecho: avisa de nuevo.
        var key = p.Reopened ? $"pqrs-reopened:{p.Id}:{p.DeadlineFrom.UtcTicks}" : $"pqrs-arrived:{p.Id}";
        await notifications.PublishAsync(new NotificationEvent(
            key, NotificationType.PqrsReceived, p.ComplexId, await ManagerRecipients.OfAsync(db, p.ComplexId, ct),
            p.Reopened ? "Reabrieron una PQRS" : "Llegó una PQRS", $"{p.Number} está en tu bandeja.", AdminLink), ct);
    }

    public async Task UpdatedAsync(PqrsCase p, PqrsEvent e, CancellationToken ct)
    {
        logger.LogInformation("PQRS {Number}: aviso al residente ({Kind})", p.Number, e.Kind);
        var answer = e.Kind == PqrsEventKind.Answer;
        await notifications.PublishAsync(new NotificationEvent(
            $"pqrs-updated:{e.Id}", NotificationType.PqrsUpdated, p.ComplexId, [p.AuthorUserId],
            answer ? "Respondieron tu PQRS" : "Hay novedades en tu PQRS",
            answer ? $"La administración respondió {p.Number}." : $"La administración actualizó {p.Number}.", "/residente/pqrs"), ct);
    }

    public async Task DueSoonAsync(PqrsCase p, PqrsDeadline deadline, CancellationToken ct)
    {
        logger.LogInformation("PQRS {Number} lleva 10 días hábiles sin respuesta: vence el {Due}", p.Number, deadline.Due);
        await notifications.PublishAsync(new NotificationEvent(
            $"pqrs-due:{p.Id}:{deadline.Due:yyyy-MM-dd}", NotificationType.PqrsDueSoon, p.ComplexId, await ManagerRecipients.OfAsync(db, p.ComplexId, ct),
            "Una PQRS está por vencer", $"{p.Number} sigue sin respuesta y vence el {TenantContract.Short(deadline.Due)}.", AdminLink), ct);
    }
}

public sealed class BookingNotificationAdapter(INotificationService notifications, RexiDbContext db, ILogger<BookingNotificationAdapter> logger) : IBookingNotifier
{
    private const string ResidentLink = "/residente/reservas";

    private static string When(Booking b, string zone) => $"{zone}, {TenantContract.Short(b.Date)} a las {b.Hour}:00";

    public async Task RequestedAsync(Booking booking, string zone, CancellationToken ct)
    {
        logger.LogInformation("Aviso a la administración: reserva {Id} de {Zone} por aprobar", booking.Id, zone);
        await notifications.PublishAsync(new NotificationEvent(
            $"booking-requested:{booking.Id}", NotificationType.BookingRequested, booking.ComplexId, await ManagerRecipients.OfAsync(db, booking.ComplexId, ct),
            "Hay una reserva por aprobar", $"{When(booking, zone)}.", "/administradora/reservas"), ct);
    }

    public async Task CancelledByClosureAsync(Booking booking, string zone, string reason, CancellationToken ct)
    {
        logger.LogInformation("Aviso al residente: reserva {Id} de {Zone} cancelada por bloqueo de fechas", booking.Id, zone);
        await notifications.PublishAsync(new NotificationEvent(
            $"booking-closure:{booking.Id}", NotificationType.BookingDecided, booking.ComplexId, [booking.BookedByUserId],
            "Cancelaron tu reserva", Trim($"{When(booking, zone)}. Motivo: {reason}"), ResidentLink), ct);
    }

    public async Task DecidedAsync(Booking booking, string zone, CancellationToken ct)
    {
        logger.LogInformation("Aviso al residente: reserva {Id} de {Zone} quedó {Status}", booking.Id, zone, booking.Status);
        var title = booking.Status switch
        {
            BookingStatus.Confirmed => "Aprobaron tu reserva",
            BookingStatus.Rejected => "Rechazaron tu reserva",
            BookingStatus.Cancelled => "Cancelaron tu reserva",
            _ => "Tu reserva cambió",
        };
        var body = string.IsNullOrWhiteSpace(booking.Reason) ? $"{When(booking, zone)}." : $"{When(booking, zone)}. {booking.Reason}";
        await notifications.PublishAsync(new NotificationEvent(
            $"booking-decided:{booking.Id}:{booking.Status}", NotificationType.BookingDecided, booking.ComplexId, [booking.BookedByUserId], title, Trim(body), ResidentLink), ct);
    }

    private static string Trim(string s) => s.Length > 300 ? s[..300] : s;
}

public sealed class VisitNotificationAdapter(INotificationService notifications, ILogger<VisitNotificationAdapter> logger) : IVisitNotifier
{
    public async Task OverdueAsync(Visit visit, CancellationToken ct)
    {
        logger.LogInformation("Visita {ShortCode} de la unidad {UnitId} vencida y sigue adentro", visit.ShortCode, visit.UnitId);
        await notifications.PublishAsync(new NotificationEvent(
            $"visit-overdue:{visit.Id}:{visit.EnteredAt?.UtcTicks}", NotificationType.VisitOverdue, visit.ComplexId, [visit.ResidentUserId],
            "Tu visita sigue adentro", "La autorización de tu visita venció y todavía no registra salida.", "/residente/visitantes"), ct);
    }
}

public sealed class ResidentNotificationAdapter(INotificationService notifications, RexiDbContext db, TimeProvider clock, ILogger<ResidentNotificationAdapter> logger) : IResidentNotifier
{
    private const string AdminLink = "/administradora/residentes";
    private const string ResidentLink = "/residente/hogar";

    public async Task TenantRetiredAsync(Resident tenant, CancellationToken ct) =>
        await PublishAsync($"tenant-retired:{tenant.Id}", tenant, await ManagerRecipients.OfAsync(db, tenant.ComplexId, ct),
            "Retiraron un arrendatario", "Un propietario retiró a su arrendatario. Revísalo en Residentes.", AdminLink, ct);

    public async Task TenantRevokedAsync(Resident tenant, CancellationToken ct) =>
        await PublishAsync($"tenant-revoked:{tenant.Id}", tenant, await OwnersAsync(tenant.UnitId, ct),
            "Cerraron el acceso de tu arrendatario", "La administración revocó el acceso del arrendatario de tu unidad.", ResidentLink, ct);

    public async Task ContractClosedAsync(Resident tenant, CancellationToken ct) =>
        await PublishAsync($"contract-closed:{tenant.Id}", tenant, await ManagerRecipients.OfAsync(db, tenant.ComplexId, ct),
            "Cerramos un acceso por fin de contrato", "El contrato de un arrendatario terminó y su acceso quedó cerrado.", AdminLink, ct);

    public async Task ContractEndingAsync(Resident tenant, CancellationToken ct)
    {
        var users = (await OwnersAsync(tenant.UnitId, ct)).ToList();
        if (tenant.UserId is { } uid) users.Add(uid);
        await PublishAsync($"contract-ending:{tenant.Id}:{tenant.ContractEnd:yyyy-MM-dd}", tenant, users,
            "El contrato de arrendamiento está por terminar", $"Termina el {TenantContract.Short(tenant.ContractEnd!.Value)}.", ResidentLink, ct);
    }

    public Task OwnershipEndedAsync(Resident seller, DateOnly since, CancellationToken ct) =>
        PublishAsync($"ownership-ended:{seller.Id}", seller, seller.UserId is { } uid ? [uid] : [],
            "Cambió el propietario de tu unidad", $"Desde el {TenantContract.Short(since)} ya no figuras como propietario.", ResidentLink, ct);

    // Uno por día y por persona: son enlaces públicos y no deben llenar la bandeja.
    public async Task InvitationRenewedAsync(Resident resident, CancellationToken ct) =>
        await PublishAsync($"invitation-renewed:{resident.Id}:{clock.GetUtcNow():yyyy-MM-dd}", resident, await ManagerRecipients.OfAsync(db, resident.ComplexId, ct),
            "Un residente pidió otro enlace", "Se le venció la invitación y ya le enviamos una nueva.", AdminLink, ct);

    public async Task DataReportedAsync(Resident resident, CancellationToken ct) =>
        await PublishAsync($"resident-data:{resident.Id}:{clock.GetUtcNow():yyyy-MM-dd}", resident, await ManagerRecipients.OfAsync(db, resident.ComplexId, ct),
            "Un residente dice que sus datos están mal", "Corrígelos en Residentes para que pueda activar su cuenta.", AdminLink, ct);

    private async Task<IReadOnlyCollection<Guid>> OwnersAsync(Guid unitId, CancellationToken ct) =>
        await db.Residents.AsNoTracking()
            .Where(r => r.UnitId == unitId && r.Relation == ResidentRelation.Owner && r.Account == ResidentAccount.Active && r.UserId != null)
            .Select(r => r.UserId!.Value).Distinct().ToListAsync(ct);

    private Task PublishAsync(string key, Resident about, IReadOnlyCollection<Guid> users, string title, string body, string link, CancellationToken ct)
    {
        logger.LogInformation("Aviso de residentes {Key} del conjunto {ComplexId}", key, about.ComplexId);
        return notifications.PublishAsync(new NotificationEvent(key, NotificationType.TenantAccess, about.ComplexId, users, title, body, link), ct);
    }
}

public sealed class ArrearsNotificationAdapter(INotificationService notifications, RexiDbContext db, ILogger<ArrearsNotificationAdapter> logger) : IArrearsNotifier
{
    public async Task BlockNoticeAsync(Guid complexId, Guid unitId, IReadOnlyList<string> rules, DateOnly appliesFrom, CancellationToken ct)
    {
        logger.LogInformation("Aviso de bloqueo por mora a la unidad {UnitId}: {Rules} desde {AppliesFrom}", unitId, string.Join(", ", rules), appliesFrom);
        var body = $"Desde el {TenantContract.Short(appliesFrom)} se restringe: {string.Join(", ", rules)}.";
        // La llave tiene un largo máximo: las restricciones van resumidas.
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('|', rules))))[..16];
        await notifications.PublishAsync(new NotificationEvent(
            $"arrears-block:{unitId}:{appliesFrom:yyyy-MM-dd}:{digest}", NotificationType.ArrearsBlock, complexId,
            await UnitRecipients.OfAsync(db, unitId, ct), "Aviso de restricciones en tu unidad", body.Truncate(300), "/residente/mi-cuenta"), ct);
    }
}

/// <summary>*Dato pendiente:* el PDF y el envío por correo; por ahora avisa en la app que el recibo ya está.</summary>
public sealed class ReceiptNotificationAdapter(INotificationService notifications, RexiDbContext db, ILogger<ReceiptNotificationAdapter> logger) : IReceiptSender
{
    public async Task SendAsync(Fee fee, CancellationToken ct)
    {
        logger.LogInformation("Recibo de {Period} enviado a la unidad {UnitId}", fee.Period, fee.UnitId);
        await notifications.PublishAsync(new NotificationEvent(
            $"fee-receipt:{fee.Id}", NotificationType.FeeReceipt, fee.ComplexId, await UnitRecipients.OfAsync(db, fee.UnitId, ct),
            "Ya está tu recibo", $"El recibo de administración de {PeriodText.Of(fee)} está en Mi cuenta.", "/residente/mi-cuenta"), ct);
    }
}

/// <summary>Recordatorios de pago (CU-1.02.12). Son para la propia unidad, por eso llevan el valor.</summary>
public sealed class PaymentReminderAdapter(INotificationService notifications, RexiDbContext db, ILogger<PaymentReminderAdapter> logger) : IPaymentReminderNotifier
{
    public Task DueSoonAsync(Fee fee, decimal pending, CancellationToken ct) => PublishAsync("fee-due", fee, NotificationType.FeeDueSoon,
        "Tu cuota está por vencer", $"La cuota de {PeriodText.Of(fee)} por {LateInterestText.Pesos(pending)} vence el {TenantContract.Short(fee.DueDate)}.", ct);

    public Task OverdueAsync(Fee fee, decimal pending, string? interest, CancellationToken ct) => PublishAsync("fee-overdue", fee, NotificationType.FeeOverdue,
        "Tu cuota venció", $"La cuota de {PeriodText.Of(fee)} por {LateInterestText.Pesos(pending)} venció el {TenantContract.Short(fee.DueDate)}."
            + (interest is null ? "" : $" Empieza a correr interés de mora: {interest}."), ct);

    private async Task PublishAsync(string key, Fee fee, NotificationType type, string title, string body, CancellationToken ct)
    {
        logger.LogInformation("Recordatorio {Key} de la cuota {Fee}", key, fee.Id);
        await notifications.PublishAsync(new NotificationEvent(
            $"{key}:{fee.Id}", type, fee.ComplexId, await UnitRecipients.OfAsync(db, fee.UnitId, ct), title, body, "/residente/mi-cuenta"), ct);
    }
}

internal static class PeriodText
{
    public static string Of(Fee fee) => DateTime.TryParseExact(fee.Period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
        ? month.ToString("MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-CO"))
        : fee.Period;
}

internal static class TextLimits
{
    public static string Truncate(this string s, int max) => s.Length > max ? s[..max] : s;
}
