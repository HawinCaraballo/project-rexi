using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Staff;

namespace Rexi.API.Controllers;

/// <summary>Usuarios de administración y portería del conjunto (A8 › Usuarios; E09 › CU-1.09.07 y .08).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/users")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexUsersController(ISender sender) : ControllerBase
{
    public sealed record CreateRequest(
        StaffRole? Role, string? Name, string? Document, string? Phone, string? Email, string? SecurityCompany, bool DataAuthorized);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StaffUserDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StaffUserDto>>> List(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new ListStaffQuery(complexId), ct));

    /// <summary>Crea la cuenta. La contraseña y el PIN temporales solo vienen en esta respuesta; null si el correo ya tenía cuenta de administración.</summary>
    [HttpPost]
    [ProducesResponseType<StaffAccessDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<StaffAccessDto>> Create(Guid complexId, CreateRequest body, CancellationToken ct)
    {
        var result = await sender.Send(
            new CreateStaffCommand(complexId, body.Role, body.Name, body.Document, body.Phone, body.Email, body.SecurityCompany, body.DataAuthorized), ct);
        NoStore();
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("{id:guid}/reset-password")]
    [ProducesResponseType<StaffAccessDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffAccessDto>> ResetPassword(Guid complexId, Guid id, CancellationToken ct) => await Reset(complexId, id, StaffSecret.Password, ct);

    [HttpPost("{id:guid}/reset-pin")]
    [ProducesResponseType<StaffAccessDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffAccessDto>> ResetPin(Guid complexId, Guid id, CancellationToken ct) => await Reset(complexId, id, StaffSecret.Pin, ct);

    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType<StaffUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffUserDto>> Deactivate(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new SetStaffActiveCommand(complexId, id, false), ct));

    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType<StaffUserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffUserDto>> Activate(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new SetStaffActiveCommand(complexId, id, true), ct));

    private async Task<ActionResult<StaffAccessDto>> Reset(Guid complexId, Guid id, StaffSecret secret, CancellationToken ct)
    {
        NoStore();
        return Reply(await sender.Send(new ResetStaffAccessCommand(complexId, id, secret), ct));
    }

    /// <summary>La respuesta lleva una contraseña: que no quede en ninguna caché.</summary>
    private void NoStore() => Response.Headers.CacheControl = "no-store";

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
