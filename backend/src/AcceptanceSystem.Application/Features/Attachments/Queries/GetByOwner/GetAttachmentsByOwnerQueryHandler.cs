using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Attachments.Queries.GetByOwner;

public sealed class GetAttachmentsByOwnerQueryHandler
    : IRequestHandler<GetAttachmentsByOwnerQuery, Result<IReadOnlyList<AttachmentDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IAttachmentAccessResolver _accessResolver;

    public GetAttachmentsByOwnerQueryHandler(
        IApplicationDbContext context,
        IAttachmentAccessResolver accessResolver)
    {
        _context = context;
        _accessResolver = accessResolver;
    }

    public async Task<Result<IReadOnlyList<AttachmentDto>>> Handle(
        GetAttachmentsByOwnerQuery request, CancellationToken ct)
    {
        var access = await _accessResolver.CheckReadAccessAsync(request.OwnerType, request.OwnerId, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<AttachmentDto>>(access.Error);

        // Файлы задачи отдаём с версией и номером круга согласования; этап/подзадача — как раньше.
        if (request.OwnerType == AttachmentOwnerType.Task)
        {
            var events = await _context.Events.AsNoTracking()
                .Where(r => r.TargetType == EventTarget.Task && r.TaskId == request.OwnerId)
                .ToListAsync(ct);

            var roundMap = TaskRoundResolver.Resolve(events);
            var taskFiles = await _context.ProjectTaskFilesAsync(request.OwnerId, roundMap, ct);
            return Result.Success(taskFiles);
        }

        var attachments = await _context.ProjectAttachmentListAsync(request.OwnerType, request.OwnerId, ct);
        return Result.Success(attachments);
    }
}
