using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Residential.Residents;

namespace Rexi.API.Controllers;

/// <summary>C6 Mi hogar (E06 › CU-1.06.06 a .10): núcleo familiar, arrendatario y contrato de una unidad del residente.</summary>
[ApiController]
[Route("api/v1/me/home")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyHomeController(ISender sender) : ControllerBase
{
    /// <summary>Sin <c>unitId</c>, la primera unidad del residente.</summary>
    [HttpGet]
    public async Task<ActionResult<MyHomeDto>> Get([FromQuery] Guid? unitId, CancellationToken ct) =>
        Reply(await sender.Send(new GetMyHomeQuery(unitId), ct));

    public sealed record FamilyRequest(string? Name, string? Document, bool Authorized);

    [HttpPost("{unitId:guid}/family")]
    public async Task<ActionResult<FamilyMemberDto>> AddFamily(Guid unitId, FamilyRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new AddFamilyMemberCommand(unitId, body.Name, body.Document, body.Authorized), ct));

    [HttpDelete("{unitId:guid}/family/{memberId:guid}")]
    public async Task<IActionResult> RemoveFamily(Guid unitId, Guid memberId, CancellationToken ct) =>
        Done(await sender.Send(new RemoveFamilyMemberCommand(unitId, memberId, Restore: false), ct));

    /// <summary>«Deshacer» después de quitar.</summary>
    [HttpPost("{unitId:guid}/family/{memberId:guid}/restore")]
    public async Task<IActionResult> RestoreFamily(Guid unitId, Guid memberId, CancellationToken ct) =>
        Done(await sender.Send(new RemoveFamilyMemberCommand(unitId, memberId, Restore: true), ct));

    public sealed record TenantRequest(string? Name, string? Document, string? Email, DateOnly? Start, DateOnly? End);

    [HttpPost("{unitId:guid}/tenant")]
    public async Task<ActionResult<TenantInvitedDto>> InviteTenant(Guid unitId, TenantRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new InviteTenantCommand(unitId, body.Name, body.Document, body.Email, body.Start, body.End), ct));

    /// <summary>¿Ese correo ya tiene cuenta en el conjunto? Para el aviso del formulario.</summary>
    [HttpGet("{unitId:guid}/tenant/has-account")]
    public async Task<ActionResult<bool>> HasAccount(Guid unitId, [FromQuery] string? email, CancellationToken ct) =>
        Reply(await sender.Send(new TenantEmailHasAccountQuery(unitId, email ?? ""), ct));

    public sealed record ContractRequest(DateOnly? End);

    [HttpPut("{unitId:guid}/tenant/contract")]
    public async Task<ActionResult<HomeTenantDto>> Extend(Guid unitId, ContractRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ExtendTenantContractCommand(unitId, body.End), ct));

    [HttpPost("{unitId:guid}/tenant/invitation")]
    public async Task<ActionResult<InvitationSentDto>> Resend(Guid unitId, CancellationToken ct) =>
        Reply(await sender.Send(new ResendTenantInvitationCommand(unitId), ct));

    [HttpPost("{unitId:guid}/tenant/retire")]
    public async Task<IActionResult> Retire(Guid unitId, CancellationToken ct) =>
        Done(await sender.Send(new RetireTenantCommand(unitId), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}
