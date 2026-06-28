using AcceptanceSystem.Application.Features.Reports.Common;
using AcceptanceSystem.Application.Features.Reports.Queries.ExportReport;
using AcceptanceSystem.Application.Features.Reports.Queries.GetReport;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "RequireMPOrAdmin")]
public class ReportsController : ControllerBase
{
    private readonly ISender _sender;

    public ReportsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] DateOnly? dateFrom = null,
        [FromQuery] DateOnly? dateTo = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetReportQuery(dateFrom, dateTo),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Export(
        [FromQuery] DateOnly? dateFrom = null,
        [FromQuery] DateOnly? dateTo = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new ExportReportQuery(dateFrom, dateTo),
            cancellationToken);

        if (result.IsFailure)
            return result.ToActionResult();

        var export = result.Value;
        return File(export.Content, export.ContentType, export.FileName);
    }
}
