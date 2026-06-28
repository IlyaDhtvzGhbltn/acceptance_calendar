using AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.CreateSubTaskTemplate;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.DeleteSubTaskTemplate;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.UpdateSubTaskTemplate;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Queries.GetSubTaskTemplates;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.SubTaskTemplates;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/subtask-templates")]
[Authorize(Policy = "RequireMPOrAdmin")]
public class SubTaskTemplatesController : ControllerBase
{
    private readonly ISender _sender;

    public SubTaskTemplatesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SubTaskTemplateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateSubTaskTemplateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new CreateSubTaskTemplateCommand(request.Role, request.Title),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<SubTaskTemplateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateSubTaskTemplateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateSubTaskTemplateCommand(id, request.Title),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new DeleteSubTaskTemplateCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SubTaskTemplateDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] SubTaskRole? role,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetSubTaskTemplatesQuery(role),
            cancellationToken);

        return result.ToActionResult();
    }
}
