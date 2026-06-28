using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Notifications.Commands.MarkAllAsRead;
using AcceptanceSystem.Application.Features.Notifications.Commands.MarkAsRead;
using AcceptanceSystem.Application.Features.Notifications.Common;
using AcceptanceSystem.Application.Features.Notifications.Queries.GetNotifications;
using AcceptanceSystem.Application.Features.Notifications.Queries.GetUnreadCount;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly ISender _sender;

    public NotificationsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? unreadOnly = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetNotificationsQuery(page, pageSize, unreadOnly),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetUnreadCountQuery(),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new MarkAsReadCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new MarkAllAsReadCommand(),
            cancellationToken);

        return result.ToActionResult();
    }
}
