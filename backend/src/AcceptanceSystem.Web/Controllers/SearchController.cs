using AcceptanceSystem.Application.Features.Search.Common;
using AcceptanceSystem.Application.Features.Search.Queries.GlobalSearch;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly ISender _sender;

    public SearchController(ISender sender)
    {
        _sender = sender;
    }

    // Глобальный поиск шапки по контрактам и задачам. Видимость по ролям — внутри хендлера.
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<GlobalSearchResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GlobalSearchQuery(q), cancellationToken);
        return result.ToActionResult();
    }
}
