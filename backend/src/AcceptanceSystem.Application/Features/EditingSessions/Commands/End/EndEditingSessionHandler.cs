using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.EditingSessions.Commands.End;

public class EndEditingSessionHandler : IRequestHandler<EndEditingSessionCommand, EndEditingSessionResult>
{
    private readonly IApplicationDbContext _context;

    public EndEditingSessionHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<EndEditingSessionResult> Handle(
        EndEditingSessionCommand request, CancellationToken ct)
    {
        // Find and delete user's session for this attachment
        var session = await _context.EditingSessions
            .FirstOrDefaultAsync(
                e => e.AttachmentId == request.AttachmentId && e.UserId == request.UserId, 
                ct);

        if (session == null)
        {
            Console.WriteLine($"[COLLAB] No active session found for user {request.UserId} on attachment {request.AttachmentId}");
            return new EndEditingSessionResult(false, null);
        }

        _context.EditingSessions.Remove(session);
        await _context.SaveChangesAsync(ct);

        Console.WriteLine($"[COLLAB] User {request.UserId} ended editing session {session.Id}");

        // Get remaining editors for this attachment
        var remainingEditors = await _context.EditingSessions
            .Where(e => e.AttachmentId == request.AttachmentId)
            .Select(e => new EditorInfo(e.UserId, e.UserName, e.StartedAt))
            .ToListAsync(ct);

        return new EndEditingSessionResult(true, remainingEditors);
    }
}
