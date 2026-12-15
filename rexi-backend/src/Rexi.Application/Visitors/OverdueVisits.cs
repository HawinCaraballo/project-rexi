using MediatR;
using Rexi.Domain.Common;
using Rexi.Domain.Visitors;

namespace Rexi.Application.Visitors;

/// <summary>Aviso al residente (app y correo). *Dato pendiente:* proveedor de correo y notificaciones de la app.</summary>
public interface IVisitNotifier
{
    Task OverdueAsync(Visit visit, CancellationToken ct);
}

/// <summary>
/// CU-1.04.10: avisa al residente cuando su visita vence y el visitante sigue adentro. Sin sanción (F4, Decisión 3).
/// Una puntual vence al pasar su fin; una frecuente, al terminar su franja de hoy. Un aviso por vencimiento:
/// se repite solo si el residente extiende o el visitante vuelve a entrar.
/// </summary>
public sealed record NotifyOverdueVisitsCommand : IRequest<int>;

public sealed class NotifyOverdueVisitsHandler(IVisitRepository visits, IVisitNotifier notifier, TimeProvider clock)
    : IRequestHandler<NotifyOverdueVisitsCommand, int>
{
    public async Task<int> Handle(NotifyOverdueVisitsCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var sent = 0;
        foreach (var v in await visits.InsideAsync(ct))
        {
            if (v.OverdueNotifiedAt is { } last && last >= v.EnteredAt) continue;
            if (VisitRules.StatusAt(v, now) is not (VisitStatus.Expired or VisitStatus.OutsideHours)) continue;
            await notifier.OverdueAsync(v, ct);
            v.OverdueNotifiedAt = now;
            sent++;
        }
        if (sent > 0) await visits.SaveChangesAsync(ct);
        return sent;
    }
}
