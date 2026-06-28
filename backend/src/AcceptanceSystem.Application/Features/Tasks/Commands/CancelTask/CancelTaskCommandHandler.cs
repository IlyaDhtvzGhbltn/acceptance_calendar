using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.CancelTask;

public sealed class CancelTaskCommandHandler
    : IRequestHandler<CancelTaskCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public CancelTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<TaskDto>> Handle(
        CancelTaskCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks
            .Include(t => t.Stage)
                .ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        if (_currentUser.Role == RoleNames.RP && task.Stage.Contract.OwnerId != _currentUser.UserId)
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        if (task.Status is TaskStatus.Completed or TaskStatus.HasComments or TaskStatus.Cancelled)
            return Result.Failure<TaskDto>(Error.TaskInvalidTransition);

        task.Cancel();

        await _notifications.NotifyTaskCancelledAsync(task, _currentUser.UserId, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
