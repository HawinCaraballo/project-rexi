using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Gate;

namespace Rexi.API.Controllers;

/// <summary>
/// Superficie B, portería (E05 › CU-1.05.01, .02 y .04 a .08 y .11). El conjunto sale del token del vigilante.
/// Portería nunca ve montos ni la tarjeta de propiedad.
/// </summary>
[ApiController]
[Route("api/v1/gate")]
[Authorize(Policy = Policies.Gate)]
public sealed class GateController(ISender sender) : ControllerBase
{
    /// <summary>Un solo campo: placa, código bajo el QR (o su valor) o unidad.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<GateSearchDto>> Search([FromQuery] string? q, CancellationToken ct) => Reply(await sender.Send(new GateSearchQuery(q), ct));

    [HttpGet("vehicles/{id:guid}")]
    public async Task<ActionResult<GateMatchDto>> Vehicle(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetGateMatchQuery(GateMatchType.Vehicle, id), ct));

    [HttpGet("visits/{id:guid}")]
    public async Task<ActionResult<GateMatchDto>> Visit(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetGateMatchQuery(GateMatchType.Visit, id), ct));

    [HttpGet("residents/{id:guid}")]
    public async Task<ActionResult<GateMatchDto>> Resident(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetGateMatchQuery(GateMatchType.Resident, id), ct));

    public sealed record VerifyRequest(Guid? UnitId, string? Document);

    /// <summary>CU-1.05.03 «Dice ser residente».</summary>
    [HttpPost("verify-resident")]
    public async Task<ActionResult<GateVerifyDto>> Verify(VerifyRequest body, CancellationToken ct) => Reply(await sender.Send(new VerifyGateResidentCommand(body.UnitId, body.Document), ct));

    [HttpGet("units")]
    public async Task<ActionResult<IReadOnlyList<GateUnitOptionDto>>> Units(CancellationToken ct) => Reply(await sender.Send(new GetGateUnitsQuery(), ct));

    [HttpGet("units/{id:guid}")]
    public async Task<ActionResult<GateUnitDto>> Unit(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetGateUnitQuery(id), ct));

    [HttpGet("summary")]
    public async Task<ActionResult<GateSummaryDto>> Summary(CancellationToken ct) => Reply(await sender.Send(new GetGateSummaryQuery(), ct));

    /// <summary>Urgencias y visitas por llegar. El tiempo real (`GateHub`) solo avisa que esta lista cambió.</summary>
    [HttpGet("alerts")]
    [ProducesResponseType<IReadOnlyList<GateAlertDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GateAlertDto>>> Alerts(CancellationToken ct) => Reply(await sender.Send(new GetGateAlertsQuery(), ct));

    /// <summary>Bitácora de hoy o, con <c>shift=true</c>, del turno abierto. Lo más reciente primero.</summary>
    [HttpGet("log")]
    public async Task<ActionResult<IReadOnlyList<GateEventDto>>> Log(CancellationToken ct, [FromQuery] bool shift = false) => Reply(await sender.Send(new GetGateLogQuery(shift), ct));

    public sealed record MoveRequest(GateMatchType Type, Guid Id, Guid? LocalId = null);

    [HttpPost("entries")]
    public async Task<ActionResult<GateEventDto>> Entry(MoveRequest body, CancellationToken ct) => Reply(await sender.Send(new RegisterGateMoveCommand(body.Type, body.Id, true, body.LocalId), ct));

    [HttpPost("exits")]
    public async Task<ActionResult<GateEventDto>> Exit(MoveRequest body, CancellationToken ct) => Reply(await sender.Send(new RegisterGateMoveCommand(body.Type, body.Id, false, body.LocalId), ct));

    public sealed record DenyRequest(string? Name, Guid? UnitId, string? Note, Guid? LocalId = null);

    [HttpPost("denials")]
    public async Task<ActionResult<GateEventDto>> Deny(DenyRequest body, CancellationToken ct) => Reply(await sender.Send(new DenyGateEntryCommand(body.Name, body.UnitId, body.Note, body.LocalId), ct));

    public sealed record QuickRequest(Guid? UnitId, string? VisitorName, string? Plate, int? DurationHours, Guid? LocalId = null);

    /// <summary>Registro rápido: el residente autorizó por teléfono.</summary>
    public sealed record EmergencyRequest(Guid? UnitId, string? Name, string? Reason, Guid? LocalId = null);

    /// <summary>F9a: entrada por urgencia a una unidad con los visitantes bloqueados por mora. Siempre entra, con motivo.</summary>
    [HttpPost("emergencies")]
    public async Task<ActionResult<GateEventDto>> Emergency(EmergencyRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new EmergencyGateEntryCommand(body.UnitId, body.Name, body.Reason, body.LocalId), ct));

    [HttpPost("quick-visits")]
    public async Task<ActionResult<GateEventDto>> Quick(QuickRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new QuickGateVisitCommand(body.UnitId, body.VisitorName, body.Plate, body.DurationHours, body.LocalId), ct));

    /// <summary>B2 «En el conjunto»: visitas adentro.</summary>
    [HttpGet("inside")]
    public async Task<ActionResult<IReadOnlyList<GateInsideDto>>> Inside(CancellationToken ct) => Reply(await sender.Send(new GetGateInsideQuery(), ct));

    /// <summary>Hora como «HH:mm».</summary>
    public sealed record CorrectionRequest(Guid? EventId, GateCorrectionKind Kind, string? Time, string? Reason);

    /// <summary>Corregir una entrada o salida con un registro nuevo; el original no se borra.</summary>
    [HttpPost("corrections")]
    public async Task<ActionResult<GateEventDto>> Correct(CorrectionRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new CorrectGateEventCommand(body.EventId, body.Kind,
            TimeOnly.TryParseExact(body.Time, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var t) ? t : null,
            body.Reason), ct));

    /// <summary>«Deshacer» del aviso, en los segundos siguientes y solo quien lo registró.</summary>
    [HttpPost("events/{id:guid}/undo")]
    public async Task<IActionResult> Undo(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new UndoGateEventCommand(id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
