using AcceptanceSystem.Application.Features.Roadmap.Common;
using AcceptanceSystem.Application.Features.Roadmap.Queries.GetRoadmap;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "RequireRPOrMPOrAdmin")]
public sealed class RoadmapController : ControllerBase
{
    private readonly ISender _sender;

    public RoadmapController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<RoadmapDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetRoadmapQuery(), cancellationToken);
        return result.ToActionResult();
    }
}
