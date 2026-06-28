using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ResubmitTask;

public sealed class ResubmitTaskCommandHandler
    : IRequestHandler<ResubmitTaskCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public ResubmitTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<TaskDto>> Handle(
        ResubmitTaskCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks
            .Include(t => t.Stage)
                .ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        if (_currentUser.Role != RoleNames.RP || task.Stage.Contract.OwnerId != _currentUser.UserId)
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        var ev = task.Resubmit(request.Comment);

        if (request.AttachmentIds is { Count: > 0 } &&
            !await TaskRoundAttachments.TryLinkToEntryAsync(
                _context, request.AttachmentIds, AttachmentOwnerType.Task, task.Id,
                ev.Id, cancellationToken))
            return Result.Failure<TaskDto>(Error.FileNotFound);

        await _notifications.NotifyTaskResubmittedAsync(task, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
