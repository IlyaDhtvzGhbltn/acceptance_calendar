using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.EditingSessions.Queries.GetEditors;

public class GetEditorsHandler : IRequestHandler<GetEditorsQuery, GetEditorsResult>
{
    private readonly IApplicationDbContext _context;

    public GetEditorsHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<GetEditorsResult> Handle(GetEditorsQuery request, CancellationToken ct)
    {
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
                Console.WriteLine($"[COLLAB]   Removing stale session: {staleSession.UserName} ({staleSession.UserId}) - last activity: {staleSession.LastActivityAt:yyyy-MM-dd HH:mm:ss} (now: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss})");
                _context.EditingSessions.Remove(staleSession);
            }
            await _context.SaveChangesAsync(ct);
        }

        var sessions = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId)
            .OrderBy(e => e.StartedAt)
            .ToListAsync(ct);

        var sessionKey = sessions.FirstOrDefault()?.SessionKey;
        
        var editors = sessions
            .Select(e => new EditorInfo(e.UserId, e.UserName, e.StartedAt))
            .ToList();

        return new GetEditorsResult(sessionKey, editors);
    }
}
