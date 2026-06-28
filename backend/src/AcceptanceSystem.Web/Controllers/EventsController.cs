using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Events.Common;
using AcceptanceSystem.Application.Features.Events.Queries.GetContractEvents;
using AcceptanceSystem.Application.Features.Events.Queries.GetEvents;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly ISender _sender;

    public EventsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<EventDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] EventTarget? targetType = null,
        [FromQuery] Guid? targetId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetEventsQuery(targetType, targetId, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("contract/{contractId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PagedList<EventDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContractEvents(
        Guid contractId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetContractEventsQuery(contractId, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }
}
