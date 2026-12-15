using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Visitors;
using Rexi.Domain.Visitors;

namespace Rexi.API.Controllers;

/// <summary>C4 Mis visitantes (E04 › CU-1.04.01, .02 y .04 a .07): las visitas de la unidad del residente.</summary>
[ApiController]
[Route("api/v1/me/visits")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyVisitsController(ISender sender) : ControllerBase
{
    /// <summary>Lista por grupo: <c>upcoming</c>, <c>inside</c>, <c>frequent</c> o <c>expired</c> (incluye canceladas).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VisitDto>>> List([FromQuery] VisitGroup? group, CancellationToken ct) =>
        Reply(await sender.Send(new GetMyVisitsQuery(group), ct));

    /// <summary>Reglas del conjunto y cupos de visitantes libres ahora.</summary>
    [HttpGet("rules")]
    public async Task<ActionResult<VisitorRulesDto>> Rules(CancellationToken ct) => Reply(await sender.Send(new GetVisitorRulesQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VisitDto>> Get(Guid id, CancellationToken ct) => Reply(await sender.Send(new GetMyVisitQuery(id), ct));

    /// <summary>Horas como «HH:mm» en Bogotá; días de 0 (domingo) a 6 (sábado).</summary>
    public sealed record CreateRequest(
        VisitKind? Kind, string? VisitorName, string? VisitorDocument, string? Plate,
        DateOnly? Date, string? Time, int? DurationHours, IReadOnlyList<int>? Days, string? From, string? To, DateOnly? EndDate);

    [HttpPost]
    public async Task<ActionResult<VisitDto>> Create(CreateRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new CreateVisitCommand(
            body.Kind, body.VisitorName, body.VisitorDocument, body.Plate, body.Date, Hour(body.Time), body.DurationHours,
            body.Days, Hour(body.From), Hour(body.To), body.EndDate), ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<VisitDto>> Cancel(Guid id, CancellationToken ct) => Reply(await sender.Send(new CancelVisitCommand(id), ct));

    public sealed record ExtendRequest(DateTimeOffset? EndsAt);

    [HttpPost("{id:guid}/extend")]
    public async Task<ActionResult<VisitDto>> Extend(Guid id, ExtendRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new ExtendVisitCommand(id, body.EndsAt), ct));

    private static TimeOnly? Hour(string? s) =>
        TimeOnly.TryParseExact(s, ["HH:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
