using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Rexi.API.Infrastructure;
using Rexi.Application.Gate;
using Rexi.Infrastructure.Identity;

namespace Rexi.API.Hubs;

/// <summary>
/// Tiempo real de portería (openspec/changes/centro-notificaciones, 5.1). Solo escucha: no tiene métodos para el cliente.
/// El conjunto sale del token del vigilante, así que nadie recibe señales de otro conjunto.
/// </summary>
[Authorize(Policy = Policies.Gate)]
public sealed class GateHub : Hub
{
    public const string Path = "/api/v1/hubs/gate";
    public const string AlertsChanged = "alertsChanged";

    public static string Group(Guid complexId) => $"gate:{complexId}";

    public override async Task OnConnectedAsync()
    {
        if (Guid.TryParse(Context.User?.FindFirst(RexiClaims.ComplexId)?.Value, out var complexId))
            await Groups.AddToGroupAsync(Context.ConnectionId, Group(complexId), Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
}

/// <summary>Señal sin datos: la pantalla vuelve a pedir la lista. Un fallo aquí no afecta la acción que la emite.</summary>
public sealed class SignalRGateAlertSignal(IHubContext<GateHub> hub, ILogger<SignalRGateAlertSignal> logger) : IGateAlertSignal
{
    public async Task ChangedAsync(Guid complexId, CancellationToken ct)
    {
        try
        {
            await hub.Clients.Group(GateHub.Group(complexId)).SendAsync(GateHub.AlertsChanged, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo avisar en tiempo real a portería del conjunto {ComplexId}", complexId);
        }
    }
}
