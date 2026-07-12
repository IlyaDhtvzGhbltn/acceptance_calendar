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

        // Get or create session key for this attachment
        // All active editors of the same attachment share the SAME session key!
        var existingSession = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId)
            .OrderByDescending(e => e.StartedAt)
            .FirstOrDefaultAsync(ct);

        string sessionKey;
        if (existingSession != null)
        {
            // Reuse existing session key
            sessionKey = existingSession.SessionKey;
            Console.WriteLine($"[COLLAB] Reusing session key {sessionKey} for attachment {request.AttachmentId}");
        }
        else
        {
            // Create new session key for this editing session
            sessionKey = $"attachment-{request.AttachmentId}-session-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            Console.WriteLine($"[COLLAB] Created new session key {sessionKey}");
        }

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

        Console.WriteLine($"[COLLAB] User {request.UserName} ({request.UserId}) started editing session {session.Id}");

        // Get all active editors for this attachment
        var editors = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId)
            .Select(e => new EditorInfo(e.UserId, e.UserName, e.StartedAt))
            .ToListAsync(ct);

        return new StartEditingSessionResult(sessionKey, editors);
    }
}
