using AcceptanceSystem.Application.Features.Stages.Commands.CreateStage;
using AcceptanceSystem.Application.Features.Stages.Commands.DeleteStage;
using AcceptanceSystem.Application.Features.Stages.Commands.UpdateStage;
using AcceptanceSystem.Application.Features.Stages.Common;
using AcceptanceSystem.Application.Features.Stages.Queries.GetStageById;
using AcceptanceSystem.Application.Features.Stages.Queries.GetStagesByContract;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.Stages;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StagesController : ControllerBase
{
    private readonly ISender _sender;

    public StagesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<StageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateStageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new CreateStageCommand(request.ContractId, request.Name, request.PlannedDate),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<StageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateStageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateStageCommand(id, request.Name, request.PlannedDate),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new DeleteStageCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("by-contract/{contractId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StageDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByContract(
        Guid contractId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetStagesByContractQuery(contractId),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<StageDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetStageByIdQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }
}
