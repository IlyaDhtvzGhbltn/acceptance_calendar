using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.CreateTask;

public sealed class CreateTaskCommandHandler
    : IRequestHandler<CreateTaskCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly IWorkingDayService _workingDays;

    public CreateTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications,
        IWorkingDayService workingDays)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
        _workingDays = workingDays;
    }

    public async Task<Result<TaskDto>> Handle(
        CreateTaskCommand request,
        CancellationToken cancellationToken)
    {
        var stage = await _context.Stages
            .Include(s => s.Contract)
            .FirstOrDefaultAsync(s => s.Id == request.StageId, cancellationToken);

        if (stage is null)
            return Result.Failure<TaskDto>(Error.StageNotFound);

        if (stage.IsCompleted)
            return Result.Failure<TaskDto>(Error.StageCompleted);

        if (_currentUser.Role == RoleNames.RP && stage.Contract.OwnerId != _currentUser.UserId)
            return Result.Failure<TaskDto>(Error.ContractAccessDenied);

        // Этап с задачей в HasComments продолжается только кругом (ParentTaskId): OneActivePerContract
        // ниже исключает HasComments, иначе не-rework-путь породил бы оторванную задачу, порвав цепочку.
        if (!request.ParentTaskId.HasValue)
        {
            var stageHasUnresolvedComments = await _context.AcceptanceTasks.AnyAsync(
                t => t.StageId == stage.Id && t.Status == TaskStatus.HasComments,
                cancellationToken);

            if (stageHasUnresolvedComments)
                return Result.Failure<TaskDto>(Error.TaskReworkRequired);

            // РП создаёт задачу только на первом незавершённом этапе ГК; на более поздний
            // этап задачу ставит МП/Админ. К доработке (ParentTaskId) не применяется.
            if (_currentUser.Role == RoleNames.RP)
            {
                var firstOpenStageId = await _context.Stages
                    .Where(s => s.ContractId == stage.ContractId && !s.IsCompleted)
                    .OrderBy(s => s.OrderNumber)
                    .Select(s => (Guid?)s.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (firstOpenStageId != stage.Id)
                    return Result.Failure<TaskDto>(Error.StageNotFirstForRP);
            }
        }

        if (_currentUser.Role == RoleNames.RP)
        {
            var hasActive = await _context.AcceptanceTasks.AnyAsync(
                t => t.Stage.ContractId == stage.ContractId
                     && t.CreatedById == _currentUser.UserId
                     && t.Status != TaskStatus.Completed
                     && t.Status != TaskStatus.HasComments
                     && t.Status != TaskStatus.Cancelled,
                cancellationToken);

            if (hasActive)
                return Result.Failure<TaskDto>(Error.TaskOneActivePerContract);
        }

        // РП даты не указывает — их назначит МП при согласовании. Если даты заданы
        // (МП/Админ создаёт сразу с датами), требуем рабочие дни; буфер ±3 не блокирует.
        if (request.PlannedStartDate.HasValue && request.PlannedEndDate.HasValue)
        {
            if (!_workingDays.IsWorkingDay(request.PlannedStartDate.Value)
                || !_workingDays.IsWorkingDay(request.PlannedEndDate.Value))
                return Result.Failure<TaskDto>(Error.TaskSlotNotWorkingDay);
        }

        // Окно-пожелание РП тоже задаётся рабочими днями (пожелание, слоты не блокирует).
        if (request.DesiredStartDate.HasValue && request.DesiredEndDate.HasValue)
        {
            if (!_workingDays.IsWorkingDay(request.DesiredStartDate.Value)
                || !_workingDays.IsWorkingDay(request.DesiredEndDate.Value))
                return Result.Failure<TaskDto>(Error.TaskSlotNotWorkingDay);
        }

        AcceptanceTask task;

        if (request.ParentTaskId.HasValue)
        {
            var parentTask = await _context.AcceptanceTasks
                .FirstOrDefaultAsync(t => t.Id == request.ParentTaskId.Value, cancellationToken);

            if (parentTask is null)
                return Result.Failure<TaskDto>(Error.TaskNotFound);

            if (parentTask.StageId != stage.Id)
                return Result.Failure<TaskDto>(Error.TaskInvalidTransition);

            if (parentTask.Status != TaskStatus.HasComments)
                return Result.Failure<TaskDto>(Error.TaskInvalidTransition);

            // Один активный круг на родителя: отменённый круг слот освобождает (можно создать
            // новый), а не-отменённый — нет. Явная проверка вместо 500 на уникальном индексе.
            var hasActiveChild = await _context.AcceptanceTasks.AnyAsync(
                t => t.ParentTaskId == parentTask.Id && t.Status != TaskStatus.Cancelled,
                cancellationToken);

            if (hasActiveChild)
                return Result.Failure<TaskDto>(Error.TaskInvalidTransition);

            task = AcceptanceTask.CreateRework(
                stage.Id, _currentUser.UserId, parentTask.Id, parentTask.RootTaskId,
                request.PlannedStartDate, request.PlannedEndDate,
                request.DesiredStartDate, request.DesiredEndDate, request.Comment);
        }
        else
        {
            task = AcceptanceTask.Create(
                stage.Id, _currentUser.UserId, request.PlannedStartDate, request.PlannedEndDate,
                request.DesiredStartDate, request.DesiredEndDate, request.Comment);
        }

        _context.AcceptanceTasks.Add(task);

        // Задача и круг доработки подаются на согласование сразу — уведомляем МП в обоих случаях.
        await _notifications.NotifyTaskCreatedAsync(task, cancellationToken);

        if (_currentUser.Role != RoleNames.RP)
            await _notifications.NotifyTaskCreatedForRpAsync(task, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
