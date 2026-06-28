using AcceptanceSystem.Application.Features.DocumentTypes.Commands.CreateDocumentType;
using AcceptanceSystem.Application.Features.DocumentTypes.Commands.DeleteDocumentType;
using AcceptanceSystem.Application.Features.DocumentTypes.Commands.UpdateDocumentType;
using AcceptanceSystem.Application.Features.DocumentTypes.Common;
using AcceptanceSystem.Application.Features.DocumentTypes.Queries.GetDocumentTypes;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.DocumentTypes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/document-types")]
public class DocumentTypesController : ControllerBase
{
    private readonly ISender _sender;

    public DocumentTypesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<DocumentTypeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateDocumentTypeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new CreateDocumentTypeCommand(
                request.Name, request.OrderNumber, request.IsActive,
                request.UsedInModernization, request.UsedInMaintenance, request.UsedInMaintenanceAdaptive,
                request.RequiredForAnalyst, request.RequiredForSre, request.RequiredForReleaseManager),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<DocumentTypeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateDocumentTypeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateDocumentTypeCommand(
                id, request.Name, request.OrderNumber, request.IsActive,
                request.UsedInModernization, request.UsedInMaintenance, request.UsedInMaintenanceAdaptive,
                request.RequiredForAnalyst, request.RequiredForSre, request.RequiredForReleaseManager),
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
            new DeleteDocumentTypeCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DocumentTypeDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetDocumentTypesQuery(), cancellationToken);

        return result.ToActionResult();
    }
}
