using Microsoft.EntityFrameworkCore;
using Rexi.Application.Common;
using Rexi.Application.Finance;
using Rexi.Application.Fines;
using Rexi.Application.Gate;
using Rexi.Application.Maintenance;
using Rexi.Application.Notifications;
using Rexi.Application.Residential.Residents;
using Rexi.Application.Surveys;
using Rexi.Application.Vehicles;
using Rexi.Domain.Finance;
using Rexi.Domain.Fines;
using Rexi.Domain.Gate;
using Rexi.Domain.Maintenance;
using Rexi.Domain.Notifications;
using Rexi.Domain.Residential;
using Rexi.Domain.Surveys;
using Rexi.Domain.Vehicles;
using Rexi.Domain.Visitors;
using Rexi.Infrastructure.Persistence;

namespace Rexi.Infrastructure.Notifications;

// Avisos de vehículos, portería, pagos, multas, encuestas y mantenimiento. Los textos no llevan montos ni datos de terceros.

public sealed class VehicleNotificationAdapter(INotificationService notifications, RexiDbContext db) : IVehicleNotifier
{
    public async Task SubmittedAsync(Vehicle v, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            $"vehicle-submitted:{v.Id}:{v.UpdatedAt.UtcTicks}", NotificationType.VehicleSubmitted, v.ComplexId, await ManagerRecipients.OfAsync(db, v.ComplexId, ct),
            "Hay un vehículo por aprobar", v.CorrectedAt is null ? "Un residente registró un vehículo. Revísalo en Vehículos." : "Un residente corrigió su vehículo. Revísalo en Vehículos.",
            "/administradora/vehiculos"), ct);

    public async Task ReviewedAsync(Vehicle v, CancellationToken ct)
    {
        var (title, body) = v.Status switch
        {
            VehicleStatus.Approved => ("Aprobaron tu vehículo", $"Portería ya ve {v.Plate} como autorizado."),
            VehicleStatus.Rejected => ("Rechazaron tu vehículo", $"{v.Plate}. Motivo: {v.RejectionReason?.TrimEnd('.')}. Corrígelo en Mis vehículos."),
            VehicleStatus.Deactivated => ("Dieron de baja tu vehículo", $"{v.Plate} ya no sale como autorizado en portería."),
            _ => ("", ""),
        };
        if (title.Length == 0) return;
        await notifications.PublishAsync(new NotificationEvent(
            $"vehicle-reviewed:{v.Id}:{v.Status}:{v.UpdatedAt.UtcTicks}", NotificationType.VehicleReviewed, v.ComplexId, [v.ResidentUserId], title, body.Truncate(300), "/residente/vehiculos"), ct);
    }
}

public sealed class GateNotificationAdapter(INotificationService notifications, RexiDbContext db) : IGateNotifier
{
    private const string AdminLink = "/administradora/porteria";

    private static string Hour(GateEvent e) => Colombia.Local(e.At).ToString("HH:mm");

    public async Task VisitArrivedAsync(GateEvent entry, Visit visit, bool onFoot, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            $"visit-arrived:{entry.Id}", NotificationType.VisitArrived, visit.ComplexId,
            // La de llamada la pudo autorizar cualquiera de la unidad.
            visit.AuthorizedByCall ? await UnitRecipients.OfAsync(db, visit.UnitId, ct) : [visit.ResidentUserId],
            "Llegó tu visita", onFoot ? $"Entró a pie a las {Hour(entry)}: no hay cupos de visitantes." : $"Portería registró su entrada a las {Hour(entry)}.",
            "/residente/visitantes"), ct);

    public async Task UnapprovedVehicleAsync(GateEvent entry, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            $"gate-unapproved:{entry.Id}", NotificationType.GateAlert, entry.ComplexId, await ManagerRecipients.OfAsync(db, entry.ComplexId, ct),
            "Entró un vehículo sin aprobar", $"Entró a las {Hour(entry)} como residente. Revísalo en Vehículos.", "/administradora/vehiculos"), ct);

    // Sin el motivo ni la unidad: puede ser de salud y el aviso se ve en la pantalla bloqueada.
    public async Task EmergencyAsync(GateEvent entry, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            $"gate-emergency:{entry.Id}", NotificationType.GateAlert, entry.ComplexId, await ManagerRecipients.OfAsync(db, entry.ComplexId, ct),
            "Entrada por urgencia", $"Portería la registró a las {Hour(entry)}. Mira el detalle en Portería.", AdminLink), ct);
}

public sealed class PaymentNotificationAdapter(INotificationService notifications, RexiDbContext db, TimeProvider clock) : IPaymentNotifier
{
    public Task AppliedAsync(Payment p, CancellationToken ct) => PublishAsync(
        $"payment-applied:{p.Id}:{p.ResolvedAt?.UtcTicks}", p, "Tu pago quedó aplicado", $"El recibo {p.ReceiptCode} está en Mi cuenta.", ct);

    public Task RejectedAsync(Payment p, CancellationToken ct) => PublishAsync(
        $"payment-rejected:{p.Id}:{p.ResolvedAt?.UtcTicks}", p, "Rechazaron tu comprobante", $"Motivo: {p.RejectionReason?.TrimEnd('.')}. Revisa tu saldo en Mi cuenta.", ct);

    public Task VoidedAsync(Payment p, bool backToArrears, CancellationToken ct) => PublishAsync(
        $"payment-voided:{p.Id}", p, "Anularon un pago de tu unidad",
        $"Motivo: {p.VoidReason?.TrimEnd('.')}. {(backToArrears ? "Tu unidad volvió a quedar en mora." : "Revisa tu saldo en Mi cuenta.")}", ct);

    // La llave va por minuto: dos toques seguidos no lo repiten.
    public Task ReceiptResentAsync(Payment p, CancellationToken ct) => PublishAsync(
        $"receipt-resent:{p.Id}:{clock.GetUtcNow():yyyyMMddHHmm}", p, "Te reenviaron un recibo", $"El recibo {p.ReceiptCode} está en Mi cuenta.", ct);

    private async Task PublishAsync(string key, Payment p, string title, string body, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            key, NotificationType.PaymentUpdated, p.ComplexId, await UnitRecipients.OfAsync(db, p.UnitId, ct), title, body.Truncate(300), "/residente/mi-cuenta"), ct);
}

public sealed class FineNotificationAdapter(INotificationService notifications, RexiDbContext db) : IFineNotifier
{
    public Task ProposedAsync(Fine f, CancellationToken ct) => ToManagersAsync(
        $"fine-proposed:{f.Id}", f, "Hay una multa por aprobar", "Portería propuso una multa. Revísala en Multas.", ct);

    public Task AppealedAsync(Fine f, CancellationToken ct) => ToManagersAsync(
        $"fine-appealed:{f.Id}", f, "Apelaron una multa", "Un residente apeló. Resuélvela en Multas.", ct);

    public Task ApprovedAsync(Fine f, CancellationToken ct) => ToUnitAsync(
        $"fine-approved:{f.Id}:{f.AppealDeadline:yyyy-MM-dd}", f, "Tu unidad tiene una multa", $"Puedes apelar hasta el {TenantContract.Short(f.AppealDeadline!.Value)}. Mira el detalle en Multas.", ct);

    public Task AppealResolvedAsync(Fine f, bool accepted, CancellationToken ct) => ToUnitAsync(
        $"fine-appeal:{f.Id}:{(accepted ? "accepted" : "rejected")}", f, accepted ? "Aceptaron tu apelación" : "Rechazaron tu apelación",
        $"{(accepted ? "La multa quedó sin efecto." : "La multa queda en firme.")} Motivo: {f.AppealResolution}", ct);

    public Task AnnulledAsync(Fine f, CancellationToken ct) => ToUnitAsync(
        $"fine-annulled:{f.Id}", f, "Anularon una multa de tu unidad", $"No se cobra. Motivo: {f.DecisionReason}", ct);

    private async Task ToManagersAsync(string key, Fine f, string title, string body, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            key, NotificationType.FineReceived, f.ComplexId, await ManagerRecipients.OfAsync(db, f.ComplexId, ct), title, body, "/administradora/multas"), ct);

    private async Task ToUnitAsync(string key, Fine f, string title, string body, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(
            key, NotificationType.FineUpdated, f.ComplexId, await UnitRecipients.OfAsync(db, f.UnitId, ct), title, body.Truncate(300), "/residente/multas"), ct);
}

public sealed class SurveyNotificationAdapter(INotificationService notifications, RexiDbContext db) : ISurveyNotifier
{
    public Task PublishedAsync(Survey s, CancellationToken ct) => PublishAsync($"survey-published:{s.Id}", s, "Hay una encuesta nueva", s.Question, ct);

    public Task ClosedAsync(Survey s, CancellationToken ct) => PublishAsync($"survey-closed:{s.Id}", s, "Ya hay resultados de una encuesta", s.Question, ct);

    private async Task PublishAsync(string key, Survey s, string title, string body, CancellationToken ct)
    {
        var units = (await db.Units.AsNoTracking().Where(u => u.ComplexId == s.ComplexId && u.IsActive).Select(u => new { u.Id, u.TowerId }).ToListAsync(ct))
            .Where(u => s.Includes(u.TowerId)).Select(u => u.Id).ToHashSet();
        var users = (await db.Residents.AsNoTracking().Where(r => r.ComplexId == s.ComplexId && r.Account == ResidentAccount.Active && r.UserId != null)
            .Select(r => new { r.UnitId, r.UserId }).ToListAsync(ct)).Where(r => units.Contains(r.UnitId)).Select(r => r.UserId!.Value).Distinct().ToList();
        await notifications.PublishAsync(new NotificationEvent(key, NotificationType.Survey, s.ComplexId, users, title, body.Truncate(300), "/residente/encuestas"), ct);
    }
}

public sealed class MaintenanceNotificationAdapter(INotificationService notifications, RexiDbContext db) : IMaintenanceNotifier
{
    // A quien la creó no se le avisa de su propia solicitud.
    public async Task CreatedAsync(Ticket t, CancellationToken ct) => await ToManagersAsync(
        $"maintenance-created:{t.Id}", t.ComplexId, (await ManagerRecipients.OfAsync(db, t.ComplexId, ct)).Where(u => u != t.RequestedByUserId).ToList(),
        "Hay una solicitud de mantenimiento", $"{t.Code}: {t.Area}", ct);

    public async Task UpcomingAsync(PreventiveTask task, CancellationToken ct) => await ToManagersAsync(
        $"maintenance-upcoming:{task.Id}:{task.NextDate:yyyy-MM-dd}", task.ComplexId, await ManagerRecipients.OfAsync(db, task.ComplexId, ct),
        "Se acerca un mantenimiento preventivo", $"{task.Area}, {TenantContract.Short(task.NextDate)}", ct);

    /// <summary>Solo si la pidió un residente: las de la administración las resuelve ella misma.</summary>
    public async Task ResolvedAsync(Ticket t, CancellationToken ct)
    {
        if (t.RequestedByUserId is not { } user || !await db.Residents.AnyAsync(r => r.ComplexId == t.ComplexId && r.UserId == user, ct)) return;
        await notifications.PublishAsync(new NotificationEvent(
            // Reabierta y resuelta otra vez es otro hecho.
            $"maintenance-resolved:{t.Id}:{t.ReopenedCount}", NotificationType.MaintenanceResolved, t.ComplexId, [user],
            "Resolvieron tu solicitud", $"{t.Code}: confirma si quedó bien o reábrela.", "/residente/mantenimiento"), ct);
    }

    private async Task ToManagersAsync(string key, Guid complexId, IReadOnlyCollection<Guid> users, string title, string body, CancellationToken ct) =>
        await notifications.PublishAsync(new NotificationEvent(key, NotificationType.MaintenanceReceived, complexId, users, title, body.Truncate(300), "/administradora/mantenimiento"), ct);
}
