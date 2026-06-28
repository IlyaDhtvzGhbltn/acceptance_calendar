using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.UpdateTaskDates;

public sealed class UpdateTaskDatesCommandHandler
    : IRequestHandler<UpdateTaskDatesCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly ISlotBlockingService _slotBlocking;
    private readonly IWorkingDayService _workingDays;
    private readonly INotificationTriggerService _notifications;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateTaskDatesCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        ISlotBlockingService slotBlocking,
        IWorkingDayService workingDays,
        INotificationTriggerService notifications,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _slotBlocking = slotBlocking;
        _workingDays = workingDays;
        _notifications = notifications;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<TaskDto>> Handle(
        UpdateTaskDatesCommand request,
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
            return Result.Failure<TaskDto>(Error.TaskCannotModify);

        var oldStart = task.PlannedStartDate;
        var oldEnd = task.PlannedEndDate;

        if (_currentUser.Role == RoleNames.RP)
        {
            if (!_workingDays.IsWorkingDay(request.NewStartDate)
                || !_workingDays.IsWorkingDay(request.NewEndDate))
                return Result.Failure<TaskDto>(Error.TaskSlotNotWorkingDay);

            var slotAvailable = await _slotBlocking.IsSlotAvailableAsync(
                request.NewStartDate, request.NewEndDate, task.Id, cancellationToken);

            if (!slotAvailable)
                return Result.Failure<TaskDto>(Error.TaskSlotBlocked);
        }

        task.UpdateDates(request.NewStartDate, request.NewEndDate);

        // Дата старта наступила и подзадачи розданы (Validated) — активируем сразу,
        // не дожидаясь фонового TaskActivationService (раз в 30 мин).
        if (task.Status == TaskStatus.Validated && task.PlannedStartDate <= _dateTimeProvider.Today)
        {
            task.Activate();
            await _notifications.NotifyTaskActivatedAsync(task, cancellationToken);
        }
        // В статусе Active даты уже были назначены при согласовании, поэтому old-значения не null.
        else if (task.Status == TaskStatus.Active)
        {
            await _notifications.NotifyTaskDateMovedAsync(
                task, oldStart!.Value, oldEnd!.Value, _currentUser.UserId, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
