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
