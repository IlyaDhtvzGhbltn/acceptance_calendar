using AcceptanceSystem.Application.Common.Extensions;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.AddSubTask;

public sealed class AddSubTaskCommandHandler
    : IRequestHandler<AddSubTaskCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public AddSubTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<SubTaskDto>> Handle(
        AddSubTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);

        var task = await _context.AcceptanceTasks
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<SubTaskDto>(Error.TaskNotFound);

        if (task.Status is not (TaskStatus.Validated or TaskStatus.Active))
            return Result.Failure<SubTaskDto>(Error.TaskCannotAddSubTask);

        var assignee = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == request.AssigneeId && u.IsActive, cancellationToken);

        if (assignee is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskAssigneeNotFound);

        if (request.Role.ToUserRole() != assignee.Role)
            return Result.Failure<SubTaskDto>(Error.SubTaskAssigneeRoleMismatch);

        // Период (если задан) — внутри окна задачи (на Validated/Active даты уже назначены).
        if (request.StartDate is { } s && request.Deadline is { } e
            && task.PlannedStartDate is { } windowStart && task.PlannedEndDate is { } windowEnd
            && (s < windowStart || e > windowEnd))
            return Result.Failure<SubTaskDto>(Error.SubTaskScheduleOutsideTaskWindow);

        var subTask = SubTask.Create(request.TaskId, request.Role, request.AssigneeId, request.Title);
        subTask.SetSchedule(request.StartDate, request.Deadline);
        _context.SubTasks.Add(subTask);

        await _notifications.NotifySubTasksCreatedBatchAsync(new[] { subTask }, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }

}
