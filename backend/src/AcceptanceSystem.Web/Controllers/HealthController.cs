using AcceptanceSystem.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;

    public HealthController(HealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<HealthReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<HealthReportDto>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var report = await _healthCheckService.CheckHealthAsync(cancellationToken);

        var dto = new HealthReportDto(
            Status: report.Status.ToString(),
            TotalDuration: report.TotalDuration.TotalMilliseconds,
            Checks: report.Entries.Select(e => new HealthCheckDto(
                Name: e.Key,
                Status: e.Value.Status.ToString(),
                Duration: e.Value.Duration.TotalMilliseconds,
                Description: e.Value.Description
            )).ToList()
        );

        var response = ApiResponse<HealthReportDto>.Ok(dto);

        return report.Status == HealthStatus.Healthy
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}

public record HealthReportDto(
    string Status,
    double TotalDuration,
    IReadOnlyList<HealthCheckDto> Checks);

public record HealthCheckDto(
    string Name,
    string Status,
    double Duration,
    string? Description);
