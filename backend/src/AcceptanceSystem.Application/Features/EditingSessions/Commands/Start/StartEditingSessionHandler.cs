using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Persistence;
using AcceptanceSystem.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.EditingSessions.Commands.Start;

public class StartEditingSessionHandler : IRequestHandler<StartEditingSessionCommand, StartEditingSessionResult>
{
    private readonly IApplicationDbContext _context;

    public StartEditingSessionHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<StartEditingSessionResult> Handle(
        StartEditingSessionCommand request, CancellationToken ct)
    {
        // Check if attachment exists
        var attachment = await _context.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);
        
        if (attachment == null)
            throw new InvalidOperationException($"Attachment {request.AttachmentId} not found");

        // Clean up stale sessions (not updated for more than 5 minutes)
        // This handles cases where user closed browser/tab without proper cleanup
        var staleThreshold = DateTime.UtcNow.AddMinutes(-5);
        var staleSessions = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId && e.LastActivityAt < staleThreshold)
            .ToListAsync(ct);

        if (staleSessions.Any())
        {
            Console.WriteLine($"[COLLAB] Cleaning up {staleSessions.Count} stale sessions (>5min inactive) for attachment {request.AttachmentId}");
            foreach (var staleSession in staleSessions)
            {
                Console.WriteLine($"[COLLAB]   Removing stale session: {staleSession.UserName} ({staleSession.UserId}) - last activity: {staleSession.LastActivityAt:yyyy-MM-dd HH:mm:ss}");
                _context.EditingSessions.Remove(staleSession);
            }
            await _context.SaveChangesAsync(ct);
        }

        // Get or create session key for this attachment
        // All active editors of the same attachment share the SAME session key!
        var anyExistingSession = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId)
            .OrderByDescending(e => e.StartedAt)
            .FirstOrDefaultAsync(ct);

        string sessionKey;
        if (anyExistingSession != null)
        {
            // Reuse existing session key
            sessionKey = anyExistingSession.SessionKey;
            Console.WriteLine($"[COLLAB] Reusing session key {sessionKey} for attachment {request.AttachmentId}");
        }
        else
        {
            // Create new session key for this editing session
            sessionKey = $"attachment-{request.AttachmentId}-session-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            Console.WriteLine($"[COLLAB] Created new session key {sessionKey}");
        }

        // Check if THIS USER already has an active session for this attachment
        var userExistingSession = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId && e.UserId == request.UserId)
            .FirstOrDefaultAsync(ct);

        bool isNewEditor = false;

        if (userExistingSession != null)
        {
            // User is re-joining the same document (e.g., after reload)
            // Just update their activity timestamp instead of creating a duplicate
            userExistingSession.LastActivityAt = DateTime.UtcNow;
            _context.EditingSessions.Update(userExistingSession);
            await _context.SaveChangesAsync(ct);

            Console.WriteLine($"[COLLAB] ✓ User {request.UserName} ({request.UserId}) RESUMED (did NOT create new session)");
            isNewEditor = false;
        }
        else
        {
            // Create new editing session for this user
            var session = new EditingSession
            {
                Id = Guid.NewGuid(),
                AttachmentId = request.AttachmentId,
                UserId = request.UserId,
                UserName = request.UserName,
                SessionKey = sessionKey,
                StartedAt = DateTime.UtcNow,
                LastActivityAt = DateTime.UtcNow
            };

            _context.EditingSessions.Add(session);
            await _context.SaveChangesAsync(ct);

            Console.WriteLine($"[COLLAB] ✗ User {request.UserName} ({request.UserId}) CREATED NEW session {session.Id}");
            isNewEditor = true;
        }

        // Get all active editors for this attachment
        var editors = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId)
            .Select(e => new EditorInfo(e.UserId, e.UserName, e.StartedAt))
            .ToListAsync(ct);

        Console.WriteLine($"[COLLAB] Total editors for attachment: {editors.Count}");
        foreach (var editor in editors)
        {
            Console.WriteLine($"[COLLAB]   - {editor.UserName} ({editor.UserId})");
        }

        return new StartEditingSessionResult(sessionKey, editors, isNewEditor);
    }
}
