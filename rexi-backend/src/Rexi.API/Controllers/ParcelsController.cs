using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Parcels;
using Rexi.Domain.Parcels;

namespace Rexi.API.Controllers;

/// <summary>B3 Encomiendas (E07 › CU-1.07.01 a .06). El conjunto sale del token del vigilante. Nunca responde el código de retiro.</summary>
[ApiController]
[Route("api/v1/gate/parcels")]
[Authorize(Policy = Policies.Gate)]
public sealed class ParcelsController(ISender mediator) : ControllerBase
{
    private const long MaxPhotoBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> Photos = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".heic", ".webp" };

    /// <summary><c>view</c>: pending (por entregar, con unidad), unassigned (sin unidad) o deliveredToday.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ParcelDto>>> List([FromQuery] ParcelView view = ParcelView.Pending, CancellationToken ct = default) =>
        Reply(await mediator.Send(new ListParcelsQuery(view), ct));

    /// <summary>CU-1.07.01: multipart con <c>unitId</c> (o <c>recipient</c> si no se sabe), <c>kind</c>, <c>sender</c> y <c>photo</c> opcional.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxPhotoBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPhotoBytes + 64 * 1024)]
    public async Task<ActionResult<ParcelDto>> Register(
        IFormFile? photo, [FromForm] Guid? unitId, [FromForm] string? recipient, [FromForm] string? kind, [FromForm] string? sender, CancellationToken ct)
    {
        var ext = Path.GetExtension(photo?.FileName ?? "").ToLowerInvariant();
        if (photo is { Length: > 0 } && !Photos.Contains(ext)) return this.ToProblem(new Error(ErrorKind.Validation, "Sube una foto en JPG, PNG, HEIC o WEBP"));
        if (photo is { Length: > MaxPhotoBytes }) return this.ToProblem(new Error(ErrorKind.Validation, "La foto pesa más de 10 MB. Tómala de nuevo."));
        ParcelKind? k = kind switch { "package" => ParcelKind.Package, "envelope" => ParcelKind.Envelope, "document" => ParcelKind.Document, _ => null };
        await using var stream = photo is { Length: > 0 } ? photo.OpenReadStream() : null;
        return Reply(await mediator.Send(new RegisterParcelCommand(unitId, recipient, k, sender, stream, ext), ct));
    }

    public sealed record AssignRequest(Guid? UnitId);

    /// <summary>CU-1.07.06: asignar la unidad a una encomienda sin unidad.</summary>
    [HttpPut("{id:guid}/unit")]
    public async Task<ActionResult<ParcelDto>> Assign(Guid id, AssignRequest body, CancellationToken ct) => Reply(await mediator.Send(new AssignParcelUnitCommand(id, body.UnitId), ct));

    /// <summary>Para el diálogo «Entregar a {unidad}».</summary>
    [HttpGet("units/{unitId:guid}")]
    public async Task<ActionResult<ParcelUnitDto>> Unit(Guid unitId, CancellationToken ct) => Reply(await mediator.Send(new GetParcelUnitQuery(unitId), ct));

    public sealed record DeliverRequest(Guid UnitId, ParcelDeliveryMethod Method, string? Code, string? ReceivedBy, Guid? PersonId, string? Document);

    /// <summary>CU-1.07.04 y .05: entrega todas las pendientes de la unidad. 422 con el campo que falla; 409 <c>codigo-bloqueado</c>.</summary>
    [HttpPost("deliveries")]
    public async Task<ActionResult<ParcelDeliveryDto>> Deliver(DeliverRequest body, CancellationToken ct) =>
        Reply(await mediator.Send(new DeliverParcelsCommand(body.UnitId, body.Method, body.Code, body.ReceivedBy, body.PersonId, body.Document), ct));

    [HttpPost("deliveries/{id:guid}/undo")]
    public async Task<IActionResult> Undo(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new UndoParcelDeliveryCommand(id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>CU-1.07.03: las encomiendas de la unidad del residente y su código de retiro (C1 Inicio).</summary>
[ApiController]
[Route("api/v1/me/parcels")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyParcelsController(ISender sender) : ControllerBase
{
    /// <summary>Sin <c>unitId</c>, la primera unidad del residente.</summary>
    [HttpGet]
    public async Task<ActionResult<MyParcelsDto>> Get([FromQuery] Guid? unitId, CancellationToken ct)
    {
        var result = await sender.Send(new GetMyParcelsQuery(unitId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
