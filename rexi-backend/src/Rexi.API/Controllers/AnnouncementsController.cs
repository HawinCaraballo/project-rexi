using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Announcements;
using Rexi.Application.Common;
using Rexi.Domain.Announcements;

namespace Rexi.API.Controllers;

/// <summary>A6 Comunicados de la administradora (E08 › CU-1.08.01 a .03).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/announcements")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class ComplexAnnouncementsController(ISender mediator) : ControllerBase
{
    private const long MaxBody = AnnouncementLimits.MaxAttachmentBytes + 64 * 1024;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AnnouncementRowDto>>> List(Guid complexId, CancellationToken ct) =>
        Reply(await mediator.Send(new GetAnnouncementsQuery(complexId), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AnnouncementDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await mediator.Send(new GetAnnouncementQuery(complexId, id), ct));

    /// <summary>Cuántos lo reciben y cuántos no tienen cuenta activa, antes de publicar.</summary>
    [HttpPost("reach")]
    public async Task<ActionResult<ReachDto>> Reach(Guid complexId, AudienceDto body, CancellationToken ct) =>
        Reply(await mediator.Send(new GetAnnouncementReachQuery(complexId, body), ct));

    /// <summary>Multipart: <c>title</c>, <c>body</c>, <c>audience</c>, <c>towerIds</c>, <c>unitIds</c>, <c>role</c>, <c>importantUntil</c>, <c>publishAt</c> (vacío = ahora) y <c>attachment</c>.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxBody)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxBody)]
    public async Task<ActionResult<Guid>> Create(Guid complexId, [FromForm] AnnouncementRequest request, CancellationToken ct)
    {
        await using var file = request.Attachment is { Length: > 0 } f ? f.OpenReadStream() : null;
        return Reply(await mediator.Send(new CreateAnnouncementCommand(complexId, request.ToInput(file)), ct));
    }

    [HttpPut("{id:guid}")]
    [RequestSizeLimit(MaxBody)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxBody)]
    public async Task<IActionResult> Update(Guid complexId, Guid id, [FromForm] AnnouncementRequest request, CancellationToken ct)
    {
        await using var file = request.Attachment is { Length: > 0 } f ? f.OpenReadStream() : null;
        return Done(await mediator.Send(new UpdateAnnouncementCommand(complexId, id, request.ToInput(file)), ct));
    }

    [HttpPost("{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid complexId, Guid id, CancellationToken ct) =>
        Done(await mediator.Send(new WithdrawAnnouncementCommand(complexId, id), ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelSchedule(Guid complexId, Guid id, CancellationToken ct) =>
        Done(await mediator.Send(new CancelScheduledAnnouncementCommand(complexId, id), ct));

    [HttpGet("{id:guid}/attachment")]
    public async Task<IActionResult> Attachment(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAnnouncementFileQuery(id, complexId), ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        var f = result.Value!;
        return File(f.Content, f.ContentType, f.FileName, enableRangeProcessing: false);
    }

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    /// <summary>Campos del formulario de A6 Nuevo comunicado.</summary>
    public sealed class AnnouncementRequest
    {
        public string? Title { get; set; }
        public string? Body { get; set; }
        public AudienceKind Audience { get; set; }
        public List<Guid>? TowerIds { get; set; }
        public List<Guid>? UnitIds { get; set; }
        public AudienceRole Role { get; set; }
        public DateOnly? ImportantUntil { get; set; }
        public DateTimeOffset? PublishAt { get; set; }
        public bool RemoveAttachment { get; set; }
        public IFormFile? Attachment { get; set; }

        public AnnouncementInput ToInput(Stream? file) =>
            new(Title, Body, Audience, TowerIds, UnitIds, Role, ImportantUntil, PublishAt, file, file is null ? null : Attachment!.FileName, RemoveAttachment);
    }
}

/// <summary>C5 Comunicados del residente (E08 › CU-1.08.04).</summary>
[ApiController]
[Route("api/v1/me/announcements")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyAnnouncementsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MyAnnouncementDto>>> List(CancellationToken ct) =>
        Reply(await mediator.Send(new GetMyAnnouncementsQuery(), ct));

    /// <summary>Marca la lectura. 404 con <c>code: comunicado-retirado</c> si la administración lo retiró.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MyAnnouncementDto>> Get(Guid id, CancellationToken ct) =>
        Reply(await mediator.Send(new GetMyAnnouncementQuery(id), ct));

    [HttpGet("{id:guid}/attachment")]
    public async Task<IActionResult> Attachment(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAnnouncementFileQuery(id, null), ct);
        if (result.IsFailure) return this.ToProblem(result.Error!);
        var f = result.Value!;
        return File(f.Content, f.ContentType, f.FileName, enableRangeProcessing: false);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
