using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rexi.API.Infrastructure;
using Rexi.Application.Common;
using Rexi.Application.Notifications;
using Rexi.Domain.Notifications;

namespace Rexi.API.Controllers;

/// <summary>Bandeja de notificaciones de quien pregunta (openspec/changes/centro-notificaciones). Nunca devuelve las de otra persona.</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
public sealed class NotificationsController(ISender sender) : ControllerBase
{
    public sealed record PreferencesRequest(IReadOnlyList<PreferenceInput>? Rows);

    /// <summary>De la más reciente a la más antigua, con el contador de no leídas.</summary>
    [HttpGet("notifications")]
    [ProducesResponseType<NotificationPageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationPageDto>> List(CancellationToken ct, int page = 1, int pageSize = 20) =>
        Reply(await sender.Send(new ListMyNotificationsQuery(page, pageSize), ct));

    [HttpGet("notifications/unread-count")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> Unread(CancellationToken ct) => Reply(await sender.Send(new GetUnreadCountQuery(), ct));

    [HttpPost("notifications/{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct) => Done(await sender.Send(new MarkNotificationReadCommand(id), ct));

    [HttpPost("notifications/read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReadAll(CancellationToken ct) => Done(await sender.Send(new MarkAllNotificationsReadCommand(), ct));

    /// <summary>Un renglón por tipo de aviso. Los críticos (mora y seguridad de la cuenta) no se apagan dentro de la app.</summary>
    [HttpGet("notification-preferences")]
    [ProducesResponseType<IReadOnlyList<PreferenceRowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PreferenceRowDto>>> Preferences(CancellationToken ct) => Reply(await sender.Send(new GetPreferencesQuery(), ct));

    [HttpPut("notification-preferences")]
    [ProducesResponseType<IReadOnlyList<PreferenceRowDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<PreferenceRowDto>>> Save(PreferencesRequest body, CancellationToken ct) =>
        Reply(await sender.Send(new SavePreferencesCommand(body.Rows), ct));

    private ActionResult<T> Reply<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);

    private IActionResult Done(Result result) => result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
}
