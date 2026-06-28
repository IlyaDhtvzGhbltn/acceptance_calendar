using AcceptanceSystem.Application.Features.Attachments.Commands.Delete;
using AcceptanceSystem.Application.Features.Attachments.Commands.SetDocumentType;
using AcceptanceSystem.Application.Features.Attachments.Commands.Upload;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Attachments.Queries.Download;
using AcceptanceSystem.Application.Features.Attachments.Queries.GetByOwner;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.Attachments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttachmentsController : ControllerBase
{
    private readonly ISender _sender;

    public AttachmentsController(ISender sender)
    {
        _sender = sender;
    }

    // --- Upload (раздельные маршруты по уровню: точное владение проверяет резолвер) ---

    [HttpPost("stages/{stageId:guid}")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<AttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> UploadToStage(
        Guid stageId, [FromForm] UploadAttachmentRequest request, CancellationToken ct) =>
        UploadAsync(AttachmentOwnerType.Stage, stageId, request, ct);

    [HttpPost("tasks/{taskId:guid}")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<AttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> UploadToTask(
        Guid taskId, [FromForm] UploadAttachmentRequest request, CancellationToken ct) =>
        UploadAsync(AttachmentOwnerType.Task, taskId, request, ct);

    [HttpPost("subtasks/{subTaskId:guid}")]
    [Authorize(Policy = "RequireAdmin")]
    [ProducesResponseType(typeof(ApiResponse<AttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public Task<IActionResult> UploadToSubTask(
        Guid subTaskId, [FromForm] UploadAttachmentRequest request, CancellationToken ct) =>
        UploadAsync(AttachmentOwnerType.SubTask, subTaskId, request, ct);

    [HttpGet("stages/{stageId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttachmentDto>>), StatusCodes.Status200OK)]
    public Task<IActionResult> GetForStage(Guid stageId, CancellationToken ct) =>
        GetByOwnerAsync(AttachmentOwnerType.Stage, stageId, ct);

    [HttpGet("tasks/{taskId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttachmentDto>>), StatusCodes.Status200OK)]
    public Task<IActionResult> GetForTask(Guid taskId, CancellationToken ct) =>
        GetByOwnerAsync(AttachmentOwnerType.Task, taskId, ct);

    [HttpGet("subtasks/{subTaskId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttachmentDto>>), StatusCodes.Status200OK)]
    public Task<IActionResult> GetForSubTask(Guid subTaskId, CancellationToken ct) =>
        GetByOwnerAsync(AttachmentOwnerType.SubTask, subTaskId, ct);

    [HttpGet("{id:guid}/download")]
    [Authorize]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new DownloadAttachmentQuery(id), ct);

        if (result.IsFailure)
            return result.ToActionResult();

        var file = result.Value;
        return File(file.Content, file.ContentType, file.FileName);
    }

    // РП-владелец может удалять файлы своей несогласованной задачи — точное право проверяет резолвер.
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new DeleteAttachmentCommand(id), ct);
        return result.ToActionResult();
    }

    // Типизация документа задачи по справочнику комплектности — только МП/Админ.
    [HttpPatch("{id:guid}/document-type")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<AttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SetDocumentType(
        Guid id, [FromBody] SetAttachmentDocumentTypeRequest request, CancellationToken ct)
    {
        var result = await _sender.Send(
            new SetAttachmentDocumentTypeCommand(id, request.DocumentTypeId), ct);
        return result.ToActionResult();
    }

    private async Task<IActionResult> UploadAsync(
        AttachmentOwnerType ownerType, Guid ownerId, UploadAttachmentRequest request, CancellationToken ct)
    {
        var result = await _sender.Send(
            new UploadAttachmentCommand(
                ownerType, ownerId, request.Kind,
                request.File.FileName, request.File.Length, request.File.OpenReadStream(),
                request.DocumentTypeId),
            ct);

        return result.ToActionResult();
    }

    private async Task<IActionResult> GetByOwnerAsync(
        AttachmentOwnerType ownerType, Guid ownerId, CancellationToken ct)
    {
        var result = await _sender.Send(new GetAttachmentsByOwnerQuery(ownerType, ownerId), ct);
        return result.ToActionResult();
    }
}
