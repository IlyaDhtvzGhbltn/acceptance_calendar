using AcceptanceSystem.Application.Features.Calendar.Common;
using AcceptanceSystem.Application.Features.Calendar.Queries.GetAvailableSlots;
using AcceptanceSystem.Application.Features.Calendar.Queries.GetCalendarView;
using AcceptanceSystem.Application.Features.Calendar.Queries.GetContractInfoByTask;
using AcceptanceSystem.Application.Features.Calendar.Queries.GetDesiredWindows;
using AcceptanceSystem.Application.Features.Calendar.Queries.GetPsiWindows;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CalendarController : ControllerBase
{
    private readonly ISender _sender;

    public CalendarController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("slots")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DateSlotDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlots(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetAvailableSlotsQuery(from, to),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("view")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CalendarTaskDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetView(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetCalendarViewQuery(from, to),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("desired-windows")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DesiredWindowDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDesiredWindows(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetDesiredWindowsQuery(from, to),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("psi-windows")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PsiWindowDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPsiWindows(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetPsiWindowsQuery(from, to),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("contract-info/{taskId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ContractDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContractInfo(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetContractInfoByTaskQuery(taskId),
            cancellationToken);

        return result.ToActionResult();
    }
}
