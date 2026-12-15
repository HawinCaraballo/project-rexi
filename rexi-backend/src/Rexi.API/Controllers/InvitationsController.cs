using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Residential.Residents;

namespace Rexi.API.Controllers;

/// <summary>C0 Activar cuenta (E06 › CU-1.06.04): sin sesión, con el enlace de la invitación.</summary>
[ApiController]
[Route("api/v1/invitations/{token}")]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public sealed class InvitationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<InvitationDto>> Get(string token, CancellationToken ct) =>
        Reply(await sender.Send(new GetInvitationQuery(token), ct));

    public sealed record ActivateRequest(bool AcceptsData, string? Password);

    /// <summary>Activa la cuenta. Después, el frontend ingresa con el correo y la contraseña.</summary>
    [HttpPost("activate")]
    public async Task<ActionResult<ActivatedDto>> Activate(string token, ActivateRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ActivateInvitationCommand(token, body.AcceptsData, body.Password), ct));

    public sealed record PasswordRequest(string? Password);

    /// <summary>El correo ya tiene cuenta: con su contraseña, la unidad se agrega a esa cuenta.</summary>
    [HttpPost("add-unit")]
    public async Task<ActionResult<ActivatedDto>> AddUnit(string token, PasswordRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new AddInvitedUnitCommand(token, body.Password), ct));

    /// <summary>Enlace vencido: envía uno nuevo y avisa a la administración.</summary>
    [HttpPost("renew")]
    public async Task<ActionResult<RenewedDto>> Renew(string token, CancellationToken ct) =>
        Reply(await sender.Send(new RenewInvitationCommand(token), ct));

    [HttpPost("report")]
    public async Task<IActionResult> Report(string token, CancellationToken ct) =>
        Done(await sender.Send(new ReportInvitationDataCommand(token), ct));

    [HttpPost("decline")]
    public async Task<IActionResult> Decline(string token, CancellationToken ct) =>
        Done(await sender.Send(new DeclineInvitationCommand(token), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}
