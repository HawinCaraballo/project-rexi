using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Maintenance;
using Rexi.Domain.Maintenance;

namespace Rexi.API.Controllers;

/// <summary>Tickets de mantenimiento de la administradora (openspec/changes/tickets-mantenimiento; *Supuesto* hasta que el CEO apruebe el alcance).</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/maintenance")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class MaintenanceController(ISender sender) : ControllerBase
{
    public sealed record AssignRequest(Guid? ProviderId, string? Note);

    public sealed record StatusRequest(TicketStatus? Status, string? Note);

    public sealed record NoteRequest(string? Note);

    /// <summary>Bandeja: del consecutivo más alto al más bajo; filtra por estado, zona exacta o proveedor. La zona sirve de historial.</summary>
    [HttpGet("tickets")]
    [ProducesResponseType<TicketPageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketPageDto>> List(
        Guid complexId, TicketStatus? status, string? area, Guid? providerId, CancellationToken ct, int page = 1, int pageSize = 20) =>
        Reply(await sender.Send(new ListTicketsQuery(complexId, status, area, providerId, page, pageSize), ct));

    [HttpGet("areas")]
    [ProducesResponseType<IReadOnlyList<AreaCount>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AreaCount>>> Areas(Guid complexId, CancellationToken ct) => Reply(await sender.Send(new ListAreasQuery(complexId), ct));

    [HttpGet("tickets/{id:guid}", Name = "GetTicket")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> Get(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new GetTicketQuery(complexId, id), ct));

    /// <summary>Multipart con <c>area</c>, <c>description</c> (10 caracteres o más) y <c>photo</c> opcional (JPG, PNG, HEIC o WEBP, 10 MB).</summary>
    [HttpPost("tickets")]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TicketDetailDto>> Create(Guid complexId, IFormFile? photo, [FromForm] string? area, [FromForm] string? description, CancellationToken ct)
    {
        if (FineFiles.Check(photo, support: false, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = photo is { Length: > 0 } ? photo.OpenReadStream() : null;
        var result = await sender.Send(new CreateTicketCommand(complexId, area, description, stream, ext), ct);
        return result.IsSuccess ? CreatedAtRoute("GetTicket", new { complexId, id = result.Value!.Ticket.Id }, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Asigna (o reasigna) a un proveedor activo: queda «Asignado». 409 si el ticket ya va más adelante.</summary>
    [HttpPost("tickets/{id:guid}/assign")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TicketDetailDto>> Assign(Guid complexId, Guid id, AssignRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new AssignTicketCommand(complexId, id, body.ProviderId, body.Note), ct));

    /// <summary>Pasa a <c>inProgress</c>, <c>resolved</c> o <c>closed</c>. Una transición que se salta pasos responde 409 y explica el siguiente.</summary>
    [HttpPost("tickets/{id:guid}/status")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailDto>> Status(Guid complexId, Guid id, StatusRequest body, CancellationToken ct) =>
        body.Status is null ? this.ToProblem(new Error(ErrorKind.Validation, "Elige el estado")) : Reply(await sender.Send(new ChangeTicketStatusCommand(complexId, id, body.Status.Value, body.Note), ct));

    /// <summary>Deshace el último cambio de estado en el primer minuto.</summary>
    [HttpPost("tickets/{id:guid}/undo")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailDto>> Undo(Guid complexId, Guid id, CancellationToken ct) =>
        Reply(await sender.Send(new UndoTicketStatusCommand(complexId, id), ct));

    [HttpPost("tickets/{id:guid}/notes")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TicketDetailDto>> Note(Guid complexId, Guid id, NoteRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new AddTicketNoteCommand(complexId, id, body.Note), ct));

    [HttpGet("tickets/{id:guid}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Photo(Guid complexId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTicketPhotoQuery(complexId, id), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Directorio de proveedores del conjunto.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/maintenance/providers")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class MaintenanceProvidersController(ISender sender) : ControllerBase
{
    public sealed record ProviderRequest(string? Name, string? Specialty, string? Contact);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProviderDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProviderDto>>> List(Guid complexId, CancellationToken ct) => Reply(await sender.Send(new ListProvidersQuery(complexId), ct));

    [HttpPost]
    [ProducesResponseType<ProviderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProviderDto>> Create(Guid complexId, ProviderRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new SaveProviderCommand(complexId, null, body.Name, body.Specialty, body.Contact), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProviderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProviderDto>> Update(Guid complexId, Guid id, ProviderRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new SaveProviderCommand(complexId, id, body.Name, body.Specialty, body.Contact), ct));

    /// <summary>Inactivo: no aparece para nuevas asignaciones y conserva su historial.</summary>
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType<ProviderDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProviderDto>> Deactivate(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new SetProviderActiveCommand(complexId, id, false), ct));

    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType<ProviderDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProviderDto>> Activate(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new SetProviderActiveCommand(complexId, id, true), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Tareas de mantenimiento preventivo: el trabajador diario crea un ticket cuando llega su fecha.</summary>
[ApiController]
[Route("api/v1/complexes/{complexId:guid}/maintenance/preventive")]
[Authorize(Policy = Policies.ManageComplex)]
public sealed class PreventiveTasksController(ISender sender) : ControllerBase
{
    public sealed record TaskRequest(string? Area, string? Description, int? Every, PeriodUnit? Unit, DateOnly? NextDate);

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PreventiveTaskDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PreventiveTaskDto>>> List(Guid complexId, CancellationToken ct) => Reply(await sender.Send(new ListPreventiveTasksQuery(complexId), ct));

    [HttpPost]
    [ProducesResponseType<PreventiveTaskDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PreventiveTaskDto>> Create(Guid complexId, TaskRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new SavePreventiveTaskCommand(complexId, null, body.Area, body.Description, body.Every, body.Unit, body.NextDate), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<PreventiveTaskDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PreventiveTaskDto>> Update(Guid complexId, Guid id, TaskRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new SavePreventiveTaskCommand(complexId, id, body.Area, body.Description, body.Every, body.Unit, body.NextDate), ct));

    /// <summary>Pausada no crea tickets hasta reanudarla.</summary>
    [HttpPost("{id:guid}/pause")]
    [ProducesResponseType<PreventiveTaskDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PreventiveTaskDto>> Pause(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new ChangePreventiveTaskCommand(complexId, id, PreventiveAction.Pause), ct));

    [HttpPost("{id:guid}/resume")]
    [ProducesResponseType<PreventiveTaskDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PreventiveTaskDto>> Resume(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new ChangePreventiveTaskCommand(complexId, id, PreventiveAction.Resume), ct));

    [HttpPost("{id:guid}/retire")]
    [ProducesResponseType<PreventiveTaskDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PreventiveTaskDto>> Retire(Guid complexId, Guid id, CancellationToken ct) => Reply(await sender.Send(new ChangePreventiveTaskCommand(complexId, id, PreventiveAction.Retire), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}

/// <summary>Mis solicitudes de mantenimiento: solo las que yo pedí.</summary>
[ApiController]
[Route("api/v1/me/maintenance")]
[Authorize(Policy = Policies.Resident)]
public sealed class MyMaintenanceController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MyTicketDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MyTicketDto>>> List(CancellationToken ct) => Reply(await sender.Send(new ListMyTicketsQuery(), ct));

    /// <summary>Multipart con <c>area</c>, <c>description</c>, <c>photo</c> opcional y <c>complexId</c> si está en más de un conjunto.</summary>
    [HttpPost]
    [RequestSizeLimit(FineFiles.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineFiles.MaxBytes + 64 * 1024)]
    [ProducesResponseType<MyTicketDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MyTicketDto>> Create(IFormFile? photo, [FromForm] Guid? complexId, [FromForm] string? area, [FromForm] string? description, CancellationToken ct)
    {
        if (FineFiles.Check(photo, support: false, out var ext) is { } bad) return this.ToProblem(bad);
        await using var stream = photo is { Length: > 0 } ? photo.OpenReadStream() : null;
        var result = await sender.Send(new CreateMyTicketCommand(complexId, area, description, stream, ext), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>Confirma que quedó resuelto: se cierra.</summary>
    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType<MyTicketDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MyTicketDto>> Confirm(Guid id, CancellationToken ct) => Reply(await sender.Send(new AnswerMyTicketCommand(id, false), ct));

    /// <summary>Reabre una sola vez: vuelve a «Asignado».</summary>
    [HttpPost("{id:guid}/reopen")]
    [ProducesResponseType<MyTicketDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MyTicketDto>> Reopen(Guid id, CancellationToken ct) => Reply(await sender.Send(new AnswerMyTicketCommand(id, true), ct));

    [HttpGet("{id:guid}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Photo(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetMyTicketPhotoQuery(id), ct);
        return result.IsSuccess ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : this.ToProblem(result.Error!);
    }

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
