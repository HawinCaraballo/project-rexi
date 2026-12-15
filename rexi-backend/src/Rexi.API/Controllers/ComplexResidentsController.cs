using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Residential.Residents;

namespace Rexi.API.Controllers;

/// <summary>A3 Residentes de la administradora (E06 › CU-1.06.01 a .03).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/residents")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexResidentsController(ISender sender) : ControllerBase
{
    /// <summary>Directorio: <c>q</c> por nombre, unidad o documento; <c>account</c> = all, notActivated, noAccount o retired.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ResidentRowDto>>> List(
        Guid complexId, [FromQuery] string? q = null, [FromQuery] AccountFilter account = AccountFilter.All,
        [FromQuery] ResidentSort sort = ResidentSort.Name, [FromQuery] bool desc = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Reply(await sender.Send(new ListResidentsQuery(complexId, q, account, sort, desc, page, pageSize), ct));

    /// <summary>Unidades para «Nuevo propietario», con el propietario de hoy.</summary>
    [HttpGet("units")]
    public async Task<ActionResult<IReadOnlyList<ResidentUnitOptionDto>>> Units(Guid complexId, CancellationToken ct) =>
        Reply(await sender.Send(new ListResidentUnitsQuery(complexId), ct));

    /// <summary>¿El correo ya es de un residente del conjunto? 204 si no.</summary>
    [HttpGet("by-email")]
    public async Task<ActionResult<ResidentMatchDto?>> ByEmail(Guid complexId, [FromQuery] string email, CancellationToken ct) =>
        Reply(await sender.Send(new FindResidentByEmailQuery(complexId, email ?? ""), ct));

    public sealed record CreateOwnerRequest(Guid? RequestId, string? Name, string? Document, string? Phone, string? Email, bool NoEmail, IReadOnlyList<Guid>? UnitIds, bool LivesInUnit = true);

    /// <summary>Registra al propietario y le envía la invitación. Idempotente por <c>requestId</c>.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateOwnerResultDto>> Create(Guid complexId, CreateOwnerRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new CreateOwnerCommand(complexId, body.RequestId, body.Name, body.Document, body.Phone, body.Email, body.NoEmail, body.UnitIds, body.LivesInUnit), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ResidentDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new GetResidentQuery(complexId, id), ct));

    /// <summary>«Reenviar invitación» o «Enviar enlace nuevo»: el enlace anterior deja de servir.</summary>
    [HttpPost("{id:guid}/invitation")]
    public async Task<ActionResult<InvitationSentDto>> Resend(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new ResendInvitationCommand(complexId, id), ct));

    public sealed record EmailRequest(string? Email);

    /// <summary>«Corregir el correo» o «Invitar por correo»: guarda el correo y envía un enlace nuevo.</summary>
    [HttpPut("{id:guid}/email")]
    public async Task<ActionResult<InvitationSentDto>> ChangeEmail(Guid complexId, Guid id, EmailRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ChangeResidentEmailCommand(complexId, id, body.Email), ct));

    /// <summary>CU-1.06.11: lo que muestra «Cambiar propietario» de la unidad.</summary>
    [HttpGet("units/{unitId:guid}/owner-change")]
    public async Task<ActionResult<OwnerChangeInfoDto>> OwnerChange(Guid complexId, Guid unitId, CancellationToken ct) =>
        Reply(await sender.Send(new GetOwnerChangeQuery(complexId, unitId), ct));

    public sealed record OwnerChangeRequest(Guid? RequestId, DateOnly? SaleDate, string? Name, string? Document, string? Phone, string? Email, bool NoEmail);

    /// <summary>CU-1.06.11: registra la venta. Idempotente por <c>requestId</c>.</summary>
    [HttpPost("units/{unitId:guid}/owner-change")]
    public async Task<ActionResult<OwnerChangedDto>> ChangeOwner(Guid complexId, Guid unitId, OwnerChangeRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ChangeOwnerCommand(complexId, unitId, body.RequestId, body.SaleDate, body.Name, body.Document, body.Phone, body.Email, body.NoEmail), ct));

    /// <summary>CU-1.06.10: «Revocar acceso» de un arrendatario. Se cierra todo lo suyo y se avisa al propietario.</summary>
    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new RevokeResidentCommand(complexId, id), ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
