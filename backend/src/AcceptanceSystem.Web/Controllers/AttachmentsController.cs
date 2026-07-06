using AcceptanceSystem.Application.Features.Attachments.Commands.Delete;
using AcceptanceSystem.Application.Features.Attachments.Commands.SetDocumentType;
using AcceptanceSystem.Application.Features.Attachments.Commands.Update;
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
using System.Text.Json.Serialization;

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
    [AllowAnonymous]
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

    // Save endpoint - ONLYOFFICE sends full document here (multipart/form-data)
    [HttpPost("{id:guid}/save")]
    [AllowAnonymous]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SaveDocument(
        Guid id, [FromForm] IFormFile file, CancellationToken ct)
    {
        Console.WriteLine($"[ONLYOFFICE] Save endpoint hit: id={id}, file={file?.FileName}, size={file?.Length}");
        
        if (file == null || file.Length == 0)
        {
            Console.WriteLine($"[ONLYOFFICE] No file provided to save endpoint");
            return BadRequest(new { error = "No file provided" });
        }

        try
        {
            Console.WriteLine($"[ONLYOFFICE] Saving full document: {file.FileName} ({file.Length} bytes)");
            
            var result = await _sender.Send(
                new UpdateAttachmentCommand(id, file.OpenReadStream(), file.Length), ct);

            if (result.IsSuccess)
            {
                Console.WriteLine($"[ONLYOFFICE] Document saved successfully: {id}");
                return Ok(new { error = 0 });
            }

            Console.WriteLine($"[ONLYOFFICE] Save command failed");
            return Ok(new { error = 1 });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ONLYOFFICE] Error in save endpoint: {ex.Message}");
            return Ok(new { error = 1 });
        }
    }

    // Callback endpoint for ONLYOFFICE Document Server to track editing status
    [HttpPost("{id:guid}/callback")]
    [AllowAnonymous]
    [Consumes("application/json")]
    public async Task<IActionResult> SaveFromOnlyOffice(
        Guid id, [FromBody] OnlyOfficeCallback callback, CancellationToken ct)
    {
        Console.WriteLine($"[ONLYOFFICE] Callback received: status={callback.Status}, key={callback.Key}");
        
        // Status codes:
        // 0 = notcreated, 1 = editing, 2 = mustsave, 3 = corrupted, 4 = closed
        
        // If status is 2 (mustsave), ONLYOFFICE should have already posted the document to saveUrl.
        // We only acknowledge the event here and avoid unsupported conversion logic.
        if (callback.Status == 2)
        {
            try
            {
                Console.WriteLine("[ONLYOFFICE] Status 2 received; requesting file export from ONLYOFFICE");
                var onlyofficeUrl = "http://localhost:8080";
                var conversionUrl = $"{onlyofficeUrl}/ConvertService.ashx";

                var conversionPayload = new
                {
                    @async = false,
                    url = $"http://host.docker.internal:5273/api/attachments/{id}/download",
                    outputtype = "docx",
                    filetype = "docx",
                    key = callback.Key
                };

                Console.WriteLine($"[ONLYOFFICE] Requesting document export from ONLYOFFICE: {conversionUrl}");

                using var httpClient = new HttpClient();
                using var jsonContent = new StringContent(
                    System.Text.Json.JsonSerializer.Serialize(conversionPayload),
                    System.Text.Encoding.UTF8,
                    "application/json"
                );

                var conversionResponse = await httpClient.PostAsync(conversionUrl, jsonContent, ct);
                var responseText = await conversionResponse.Content.ReadAsStringAsync(ct);
                Console.WriteLine($"[ONLYOFFICE] Conversion response: {responseText}");

                if (conversionResponse.IsSuccessStatusCode)
                {
                    var fileUrl = ParseConvertServiceFileUrl(responseText);
                    if (!string.IsNullOrEmpty(fileUrl))
                    {
                        var fileResponse = await httpClient.GetAsync(fileUrl, ct);
                        if (fileResponse.IsSuccessStatusCode)
                        {
                            using var fileStream = await fileResponse.Content.ReadAsStreamAsync(ct);
                            var fileLength = fileResponse.Content.Headers.ContentLength ?? fileStream.Length;

                            Console.WriteLine($"[ONLYOFFICE] Exported document: {fileLength} bytes");

                            var result = await _sender.Send(
                                new UpdateAttachmentCommand(id, fileStream, fileLength), ct);

                            if (result.IsSuccess)
                            {
                                Console.WriteLine($"[ONLYOFFICE] File saved successfully: {id}");
                                return Ok(new { error = 0 });
                            }
                        }
                    }
                }

                if (!string.IsNullOrEmpty(callback.ChangesUrl))
                {
                    Console.WriteLine($"[ONLYOFFICE] Export failed, using changesUrl as fallback");
                    var fileResponse = await httpClient.GetAsync(callback.ChangesUrl, ct);
                    if (fileResponse.IsSuccessStatusCode)
                    {
                        using var fileStream = await fileResponse.Content.ReadAsStreamAsync(ct);
                        var fileLength = fileResponse.Content.Headers.ContentLength ?? fileStream.Length;
                        var result = await _sender.Send(
                            new UpdateAttachmentCommand(id, fileStream, fileLength), ct);

                        if (result.IsSuccess)
                            return Ok(new { error = 0 });
                    }
                }

                return Ok(new { error = 1 });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ONLYOFFICE] Error: {ex.GetType().Name} - {ex.Message}");
                return Ok(new { error = 1 });
            }
        }

        Console.WriteLine($"[ONLYOFFICE] Status {callback.Status} acknowledged");
        return Ok(new { error = 0 });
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

    private static string? ParseConvertServiceFileUrl(string responseJson)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(responseJson);
            if (doc.RootElement.TryGetProperty("fileUrl", out var fileUrlElement))
                return fileUrlElement.GetString();
        }
        catch
        {
            // ignore parse errors
        }
        return null;
    }
}
