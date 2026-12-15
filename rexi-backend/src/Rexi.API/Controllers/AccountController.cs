using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Finance;

namespace Rexi.API.Controllers;

/// <summary>C2 Mi cuenta (E02 › CU-1.02.06): saldo y cuotas enviadas de la unidad del residente.</summary>
[ApiController]
[Route("api/v1/me/account")]
[Authorize(Policy = Policies.Resident)]
public sealed class AccountController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AccountDto>> Get(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyAccountQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
