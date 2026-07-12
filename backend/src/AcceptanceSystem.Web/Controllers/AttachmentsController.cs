using AcceptanceSystem.Application.Features.Attachments.Commands.Delete;
using AcceptanceSystem.Application.Features.Attachments.Commands.SetDocumentType;
using AcceptanceSystem.Application.Features.Attachments.Commands.Update;
using AcceptanceSystem.Application.Features.Attachments.Commands.Upload;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Attachments.Queries.Download;
using AcceptanceSystem.Application.Features.Attachments.Queries.GetByOwner;
using AcceptanceSystem.Application.Features.Attachments.Queries.GetInfo;
using AcceptanceSystem.Application.Features.EditingSessions.Commands.Start;
using AcceptanceSystem.Application.Features.EditingSessions.Commands.End;
using AcceptanceSystem.Application.Features.EditingSessions.Queries.GetEditors;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.Attachments;
using AcceptanceSystem.Web.Hubs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json.Serialization;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttachmentsController : ControllerBase
{
    private readonly ISender _sender;
    private readonly IHubContext<EditingHub> _editingHub;
    private readonly IApplicationDbContext _context;
    private static readonly Dictionary<Guid, DateTime> LastSuccessfulSaveTime = new();
    private static readonly Dictionary<Guid, TaskCompletionSource<bool>> PendingSaveRequests = new();
    private static readonly object PendingSaveLock = new();

    public AttachmentsController(ISender sender, IHubContext<EditingHub> editingHub, IApplicationDbContext context)
    {
        _sender = sender;
        _editingHub = editingHub;
        _context = context;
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

    // Get attachment metadata (size, updated date) - used by frontend to check if file was saved
    [HttpGet("{id:guid}/info")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttachmentInfo(Guid id, CancellationToken ct)
    {
        var attachment = await _sender.Send(new GetAttachmentInfoQuery(id), ct);
        if (attachment.IsFailure)
            return attachment.ToActionResult();

        return Ok(attachment.Value);
    }

    // Frontend calls this to wait for OnlyOffice to send save callback
    [HttpPost("{id:guid}/wait-for-save")]
    [AllowAnonymous]
    public async Task<IActionResult> WaitForSave(Guid id, CancellationToken ct)
    {
        Console.WriteLine($"[ONLYOFFICE] Frontend waiting for save on: {id}");
        
        var tcs = new TaskCompletionSource<bool>();
        
        lock (PendingSaveLock)
        {
            PendingSaveRequests[id] = tcs;
        }
        
        try
        {
            // Wait up to 5 minutes for callback to complete the save
            using (ct.Register(() => tcs.TrySetCanceled()))
            {
                var completedTask = await Task.WhenAny(
                    tcs.Task, 
                    Task.Delay(300000, ct)  // 5 minute timeout
                );
                
                if (completedTask == tcs.Task && tcs.Task.IsCompletedSuccessfully)
                {
                    Console.WriteLine($"[ONLYOFFICE] ✓ Callback completed save for: {id}");
                    return Ok(new { saved = true });
                }
                
                Console.WriteLine($"[ONLYOFFICE] ⚠ Timeout waiting for callback: {id}");
                return StatusCode(408, new { saved = false });
            }
        }
        finally
        {
            lock (PendingSaveLock)
            {
                PendingSaveRequests.Remove(id);
            }
        }
    }

    // Check if attachment was recently saved by ONLYOFFICE callback
    [HttpGet("{id:guid}/check-save")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult CheckSaveStatus(Guid id)
    {
        lock (LastSuccessfulSaveTime)
        {
            var hasSaveRecord = LastSuccessfulSaveTime.TryGetValue(id, out var saveTime);
            
            // Return save time as milliseconds since Unix epoch (to match JavaScript Date.now())
            long? saveTimeMs = null;
            if (hasSaveRecord)
            {
                // Convert DateTime to milliseconds since epoch
                var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                saveTimeMs = (long)(saveTime - epoch).TotalMilliseconds;
            }
            
            Console.WriteLine($"[ONLYOFFICE] Check save status for {id}: hasSaveRecord={hasSaveRecord}, saveTime={saveTimeMs}");
            
            return Ok(new { saved = hasSaveRecord, saveTime = saveTimeMs });
        }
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
        string statusName = callback.Status switch
        {
            1 => "EDITING",
            2 => "MUSTSAVE",
            3 => "CORRUPTED",
            4 => "CLOSED",
            6 => "FORCESAVE",
            _ => "UNKNOWN"
        };
        Console.WriteLine($"[ONLYOFFICE] Callback received: status={callback.Status} ({statusName}), url={(!string.IsNullOrEmpty(callback.Url) ? "HAS FILE" : "NO FILE")}");
        
        // Status codes: 1=editing, 2=mustsave, 3=corrupted, 4=closed, 6=forcesave
        if (callback.Status == 2 || callback.Status == 6)
        {
            // MUSTSAVE or FORCESAVE
            // Update LastActivityAt for all active sessions (indicates document is being edited)
            try
            {
                var activeSessions = await _context.EditingSessions
                    .Where(e => e.AttachmentId == id)
                    .ToListAsync(ct);
                
                if (activeSessions.Any())
                {
                    Console.WriteLine($"[ONLYOFFICE] Updating LastActivityAt for {activeSessions.Count} active sessions");
                    foreach (var session in activeSessions)
                    {
                        session.LastActivityAt = DateTime.UtcNow;
                    }
                    await _context.SaveChangesAsync(ct);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ONLYOFFICE] Warning: Could not update session activity: {ex.Message}");
                // Don't fail the callback if we can't update sessions
            }

            if (!string.IsNullOrEmpty(callback.Url))
            {
                // Has URL - download and save the file
                Console.WriteLine($"[ONLYOFFICE] ⚡ Processing save: status={statusName}, saving file");
                await SaveFileFromUrl(id, callback.Url, callback.Users, ct);
            }
            else
            {
                // No URL - file might not have changed (especially for periodic forcesave)
                Console.WriteLine($"[ONLYOFFICE] ⚠️ Status={statusName} but no URL provided - file unchanged, skipping save");
            }
            
            // For MUSTSAVE (2), notify the waiting frontend
            if (callback.Status == 2)
            {
                lock (PendingSaveLock)
                {
                    if (PendingSaveRequests.TryGetValue(id, out var tcs))
                    {
                        Console.WriteLine($"[ONLYOFFICE] → Notifying frontend: save complete (status=2)");
                        tcs.TrySetResult(true);
                        PendingSaveRequests.Remove(id);
                    }
                }
            }
            // For FORCESAVE (6), just acknowledge without waking frontend (polling will detect changes)
            Console.WriteLine($"[ONLYOFFICE] ✓ Callback processed: status={statusName}");
            return Ok(new { error = 0 });
        }
        else if (callback.Status == 4)
        {
            // CLOSED - editing ended
            Console.WriteLine($"[ONLYOFFICE] 📪 Editor closed (status=4)");
            
            if (!string.IsNullOrEmpty(callback.Url))
            {
                // If there's a URL, file has changes - save it
                Console.WriteLine($"[ONLYOFFICE] File has changes, saving...");
                await SaveFileFromUrl(id, callback.Url, callback.Users, ct);
            }
            else
            {
                Console.WriteLine($"[ONLYOFFICE] No file URL (no changes made)");
            }
            
            // CRITICAL: Always notify frontend when editor closes (status=4)
            // This ensures modal closes even if file wasn't changed
            Console.WriteLine($"[ONLYOFFICE] ✓ Editing complete, notifying frontend");
            lock (PendingSaveLock)
            {
                if (PendingSaveRequests.TryGetValue(id, out var tcs))
                {
                    Console.WriteLine($"[ONLYOFFICE] → Waking up waiting frontend");
                    tcs.TrySetResult(true);
                    PendingSaveRequests.Remove(id);
                }
            }
            return Ok(new { error = 0 });
        }
        else
        {
            // Status 1 (EDITING) or other - just acknowledge
            Console.WriteLine($"[ONLYOFFICE] ℹ Status={statusName} - acknowledged");
            return Ok(new { error = 0 });
        }
    }

    private async Task SaveFileFromUrl(Guid id, string fileUrl, List<string>? callbackUsers, CancellationToken ct)
    {
        try
        {
            var uri = new Uri(fileUrl);
            var localUrl = new UriBuilder(uri) { Host = "localhost", Port = 8080 }.Uri.ToString();
            Console.WriteLine($"[ONLYOFFICE] Downloading from: {localUrl}");

            using var httpClient = new HttpClient();
            var fileResponse = await httpClient.GetAsync(localUrl, ct);
            if (!fileResponse.IsSuccessStatusCode)
            {
                Console.WriteLine($"[ONLYOFFICE] ✗ Download failed: {fileResponse.StatusCode}");
                return;
            }

            var fileBytes = await fileResponse.Content.ReadAsByteArrayAsync(ct);
            var fileStream = new MemoryStream(fileBytes);
            var fileLength = (long)fileBytes.Length;

            Console.WriteLine($"[ONLYOFFICE] Downloaded {fileLength} bytes, updating attachment...");

            var result = await _sender.Send(
                new UpdateAttachmentCommand(id, fileStream, fileLength), ct);

            if (result.IsSuccess)
            {
                Console.WriteLine($"[ONLYOFFICE] ✓ File updated successfully: {id}");
                
                // Record successful save time
                lock (LastSuccessfulSaveTime)
                {
                    LastSuccessfulSaveTime[id] = DateTime.UtcNow;
                }

                // Determine who saved: prefer callbackUsers list from ONLYOFFICE (most accurate)
                var editorsResult = await _sender.Send(new GetEditorsQuery(id), ct);
                var editors = editorsResult.Editors;

                // Find matching editor by userId from ONLYOFFICE callback
                var savingUserId = (Guid?)null;
                var savingUserName = string.Empty;

                if (callbackUsers != null && callbackUsers.Count > 0 &&
                    Guid.TryParse(callbackUsers[0], out var parsedUserId))
                {
                    var matched = editors.FirstOrDefault(e => e.UserId == parsedUserId);
                    if (matched != null)
                    {
                        savingUserId = matched.UserId;
                        savingUserName = matched.UserName;
                    }
                }

                if (savingUserId == null && editors.Count > 0)
                {
                    savingUserId = editors[0].UserId;
                    savingUserName = editors[0].UserName;
                }

                if (savingUserId != null)
                {
                    // Notify all subscribers that document was updated
                    await _editingHub.Clients.Group($"document-{id}")
                        .SendAsync("DocumentUpdated", new
                        {
                            attachmentId = id,
                            updatedByUserId = savingUserId,
                            updatedByUserName = savingUserName,
                            timestamp = DateTime.UtcNow
                        }, ct);
                    
                    Console.WriteLine($"[ONLYOFFICE] 📢 Notified all editors: document updated by {savingUserName} (id={savingUserId})");
                }
            }
            else
            {
                Console.WriteLine($"[ONLYOFFICE] ✗ Update command failed");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ONLYOFFICE] ✗ Error downloading/saving: {ex.GetType().Name} - {ex.Message}");
        }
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

    // --- Collaborative Editing ---
    
    /// <summary>
    /// Start collaborative editing session for attachment
    /// </summary>
    [HttpPost("{id:guid}/editing/start")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> StartEditing(Guid id, CancellationToken ct)
    {
        // Get user ID and name from JWT claims
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userNameClaim = User.FindFirst(ClaimTypes.Name)?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(ApiResponse<object>.Fail("Auth.InvalidContext", "Invalid user context"));
        }
        
        // If username is missing from JWT claims, try to get it from database
        var userName = userNameClaim;
        if (string.IsNullOrEmpty(userName))
        {
            // Try to get user name from database using LINQ
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId, ct);
            
            if (user != null)
            {
                userName = user.FullName;
            }
            else
            {
                // Fallback: generate a placeholder name from userId
                // This should rarely happen - indicates missing user in database
                userName = $"Unknown {userId:N}".Substring(0, 16);
                Console.WriteLine($"[COLLAB] Warning: User {userId} not found in database for editing session");
            }
        }
        
        var result = await _sender.Send(
            new StartEditingSessionCommand(id, userId, userName), ct);
        
        // Notify other editors through WebSocket when this editor joins/resumes
        // Send EditorJoined event AND the full updated editors list for reliability
        try
        {
            var groupName = $"document-{id}";
            
            // 1. Send EditorJoined event (for real-time notification)
            Console.WriteLine($"[COLLAB] Sending EditorJoined to group '{groupName}' for {userName}");
            await _editingHub.Clients.Group(groupName)
                .SendAsync("EditorJoined", new
                {
                    attachmentId = id.ToString(),
                    userId = userId,
                    userName = userName,
                    isNewEditor = result.IsNewEditor,
                    timestamp = DateTime.UtcNow
                }, ct);
            Console.WriteLine($"[COLLAB] ✓ Sent EditorJoined notification for {userName} (IsNewEditor={result.IsNewEditor}) to group '{groupName}'");
            
            // 2. Send full editors list update (for reliability - ensures list is always in sync)
            var editorsData = result.Editors.Select(e => new 
            { 
                e.UserId, 
                e.UserName, 
                e.JoinedAt 
            }).ToList();
            
            Console.WriteLine($"[COLLAB] Sending EditorsListUpdated to group '{groupName}' with {editorsData.Count} editors");
            await _editingHub.Clients.Group(groupName)
                .SendAsync("EditorsListUpdated", new
                {
                    attachmentId = id.ToString(),
                    editors = editorsData,
                    timestamp = DateTime.UtcNow
                }, ct);
            Console.WriteLine($"[COLLAB] ✓ Sent EditorsListUpdated with {editorsData.Count} editors to group '{groupName}'");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[COLLAB] ⚠️ Error sending WebSocket notifications: {ex.Message}");
            Console.WriteLine($"[COLLAB] Exception: {ex}");
        }
        
        return Ok(new
        {
            sessionKey = result.SessionKey,
            editors = result.Editors.Select(e => new { e.UserId, e.UserName, e.JoinedAt }).ToList()
        });
    }

    /// <summary>
    /// End collaborative editing session
    /// </summary>
    [HttpPost("{id:guid}/editing/end")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> EndEditing(Guid id, CancellationToken ct)
    {
        // Get user ID from JWT claims
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            Console.WriteLine($"[COLLAB] ✗ EndEditing called without valid auth for attachment {id}");
            return Unauthorized(ApiResponse<object>.Fail("Auth.InvalidContext", "Invalid user context"));
        }

        Console.WriteLine($"[COLLAB] EndEditing called: user={userId}, attachment={id}");
        
        // Get user name before deleting session
        var userNameClaim = User.FindFirst(ClaimTypes.Name)?.Value;
        var userName = userNameClaim;
        if (string.IsNullOrEmpty(userName))
        {
            // Try to get user name from database using LINQ
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId, ct);
            
            if (user != null)
            {
                userName = user.FullName;
            }
            else
            {
                userName = $"Unknown {userId:N}".Substring(0, 16);
            }
        }
        
        var result = await _sender.Send(
            new EndEditingSessionCommand(id, userId), ct);
        
        if (result.Success)
        {
            Console.WriteLine($"[COLLAB] ✓ Session ended for user {userId} ({userName}) on attachment {id}");
            Console.WriteLine($"[COLLAB] Remaining editors: {result.RemainingEditors?.Count ?? 0}");
            
            // Notify other editors through WebSocket that this editor left
            // Send both EditorLeft event AND the updated editors list for reliability
            try
            {
                // 1. Send EditorLeft event (for real-time notification)
                await _editingHub.Clients.Group($"document-{id}")
                    .SendAsync("EditorLeft", new
                    {
                        attachmentId = id.ToString(),
                        userId = userId,
                        userName = userName,
                        timestamp = DateTime.UtcNow
                    }, ct);
                Console.WriteLine($"[COLLAB] ✓ Sent EditorLeft notification for {userName}");
                
                // 2. Send updated editors list (for reliability)
                List<dynamic> editorsData;
                if (result.RemainingEditors != null && result.RemainingEditors.Count > 0)
                {
                    editorsData = result.RemainingEditors.Select(e => (dynamic)new 
                    { 
                        e.UserId, 
                        e.UserName, 
                        e.JoinedAt 
                    }).ToList();
                }
                else
                {
                    editorsData = new List<dynamic>();
                }
                
                await _editingHub.Clients.Group($"document-{id}")
                    .SendAsync("EditorsListUpdated", new
                    {
                        attachmentId = id.ToString(),
                        editors = editorsData,
                        timestamp = DateTime.UtcNow
                    }, ct);
                Console.WriteLine($"[COLLAB] ✓ Sent EditorsListUpdated with {editorsData.Count} remaining editors");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[COLLAB] ⚠️ Error sending WebSocket notifications: {ex.Message}");
            }
        }
        else
        {
            Console.WriteLine($"[COLLAB] ⚠️ No session found to end for user {userId} ({userName}) on attachment {id}");
        }
        
        return Ok(new
        {
            success = result.Success,
            editors = result.RemainingEditors?.Select(e => new { e.UserId, e.UserName, e.JoinedAt }).ToList()
        });
    }

    /// <summary>
    /// Get list of active editors for attachment
    /// </summary>
    [HttpGet("{id:guid}/editing/editors")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEditors(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetEditorsQuery(id), ct);
        
        return Ok(new
        {
            sessionKey = result.SessionKey,
            editors = result.Editors.Select(e => new { e.UserId, e.UserName, e.JoinedAt }).ToList()
        });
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
