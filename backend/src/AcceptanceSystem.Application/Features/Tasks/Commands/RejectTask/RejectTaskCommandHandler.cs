using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.RejectTask;

public sealed class RejectTaskCommandHandler
    : IRequestHandler<RejectTaskCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public RejectTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<TaskDto>> Handle(
        RejectTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        var task = await _context.AcceptanceTasks
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        var ev = task.Reject(request.Comment);

        if (request.AttachmentIds is { Count: > 0 } &&
            !await TaskRoundAttachments.TryLinkToEntryAsync(
                _context, request.AttachmentIds, AttachmentOwnerType.Task, task.Id,
                ev.Id, cancellationToken))
            return Result.Failure<TaskDto>(Error.FileNotFound);

        await _notifications.NotifyTaskRejectedAsync(task, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
