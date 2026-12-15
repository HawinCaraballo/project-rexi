using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Vehicles;
using Rexi.Domain.Vehicles;

namespace Rexi.API.Controllers;

/// <summary>C3 Mis vehículos (E03 › CU-1.03.01, .02 y .05): los vehículos de la unidad del residente.</summary>
[ApiController]
[Route("api/v1/me/vehicles")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyVehiclesController(ISender sender) : ControllerBase
{
    /// <summary>Peso máximo de la tarjeta: 10 MB, como el comprobante (*Supuesto*; T-1.03.01 lo deja a ingeniería).</summary>
    private const long MaxCardBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
        [".heic"] = "image/heic", [".webp"] = "image/webp",
    };

    [HttpGet]
    public async Task<ActionResult<MyVehiclesDto>> Get(CancellationToken ct) => Reply(await sender.Send(new GetMyVehiclesQuery(), ct));

    /// <summary>CU-1.03.01: multipart con <c>type</c> (car o motorcycle), <c>plate</c>, <c>brand</c>, <c>color</c>, <c>otherFormat</c> y <c>card</c>.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxCardBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxCardBytes + 64 * 1024)]
    public async Task<ActionResult<VehicleDto>> Register(
        IFormFile? card, [FromForm] string? type, [FromForm] string? plate, [FromForm] string? brand, [FromForm] string? color,
        [FromForm] bool otherFormat, CancellationToken ct)
    {
        var ext = Path.GetExtension(card?.FileName ?? "");
        if (card is not null && card.Length > 0 && !Allowed.ContainsKey(ext))
            return this.ToProblem(new Error(ErrorKind.Validation, "Sube la foto de la tarjeta de propiedad"));
        if (card is not null && card.Length > MaxCardBytes)
            return this.ToProblem(new Error(ErrorKind.Validation, "La foto pesa más de 10 MB. Tómala de nuevo o sube un PDF más liviano."));

        VehicleType? kind = type switch { "car" => VehicleType.Car, "motorcycle" => VehicleType.Motorcycle, _ => null };
        await using var stream = card is { Length: > 0 } ? card.OpenReadStream() : null;
        var result = await sender.Send(new RegisterVehicleCommand(
            kind, plate, brand, color, otherFormat, stream, ext.ToLowerInvariant(), card?.FileName, stream is null ? null : Allowed[ext]), ct);
        return Reply(result);
    }

    /// <summary>CU-1.03.03 y .04: corrige un rechazado o edita un aprobado. Mismo multipart que el registro; <c>card</c> es opcional.</summary>
    [HttpPut("{id:guid}")]
    [RequestSizeLimit(MaxCardBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxCardBytes + 64 * 1024)]
    public async Task<ActionResult<VehicleDto>> Update(
        Guid id, IFormFile? card, [FromForm] string? type, [FromForm] string? plate, [FromForm] string? brand, [FromForm] string? color,
        [FromForm] bool otherFormat, CancellationToken ct)
    {
        var ext = Path.GetExtension(card?.FileName ?? "");
        if (card is not null && card.Length > 0 && !Allowed.ContainsKey(ext))
            return this.ToProblem(new Error(ErrorKind.Validation, "Sube la foto de la tarjeta de propiedad"));
        if (card is not null && card.Length > MaxCardBytes)
            return this.ToProblem(new Error(ErrorKind.Validation, "La foto pesa más de 10 MB. Tómala de nuevo o sube un PDF más liviano."));
        VehicleType? kind = type switch { "car" => VehicleType.Car, "motorcycle" => VehicleType.Motorcycle, _ => null };
        await using var stream = card is { Length: > 0 } ? card.OpenReadStream() : null;
        var result = await sender.Send(new UpdateMyVehicleCommand(
            id, kind, plate, brand, color, otherFormat, stream, ext.ToLowerInvariant(), card?.FileName, stream is null ? null : Allowed[ext]), ct);
        return Reply(result);
    }

    /// <summary>CU-1.03.05: retira una solicitud por aprobar (se borra).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new WithdrawVehicleCommand(id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>CU-1.03.05: da de baja un vehículo aprobado; queda en el historial.</summary>
    [HttpPost("{id:guid}/deactivate")]
    public async Task<ActionResult<VehicleDto>> Deactivate(Guid id, CancellationToken ct) => Reply(await sender.Send(new DeactivateMyVehicleCommand(id), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
