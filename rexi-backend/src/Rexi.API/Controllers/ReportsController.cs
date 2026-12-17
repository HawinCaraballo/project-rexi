using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Reports;

namespace Rexi.API.Controllers;

/// <summary>A7 Informe de asamblea (E08 › CU-1.08.09): cifras agregadas, sin datos personales.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/reports/assembly")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ReportsController(ISender mediator) : ControllerBase
{
    /// <summary>Periodo como AAAA-MM: <c>?from=2026-01&amp;to=2026-12</c> para el año.</summary>
    [HttpGet]
    public async Task<ActionResult<AssemblyReportDto>> Get(Guid complexId, [FromQuery] string? from, [FromQuery] string? to, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAssemblyReportQuery(complexId, from, to), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>El PDF del periodo, con la nota de cada sección (claves: recaudo, cartera, pqrs, zonas, accesos).</summary>
    [HttpPost("pdf")]
    public async Task<IActionResult> Pdf(Guid complexId, AssemblyPdfRequest body, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAssemblyReportPdfCommand(complexId, body.From, body.To, body.Notes), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }
}

public sealed record AssemblyPdfRequest(string? From, string? To, Dictionary<string, string>? Notes);

/// <summary>Panel de inicio de la administradora: recaudo, cartera, PQRS, portería y encomiendas (cifras agregadas).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/dashboard")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class DashboardController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(Guid complexId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetDashboardQuery(complexId), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
