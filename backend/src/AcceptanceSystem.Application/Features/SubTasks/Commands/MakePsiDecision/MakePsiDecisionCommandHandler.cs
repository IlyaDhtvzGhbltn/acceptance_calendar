using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.MakePsiDecision;

public sealed class MakePsiDecisionCommandHandler
    : IRequestHandler<MakePsiDecisionCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly ITaskCompletionService _taskCompletion;

    public MakePsiDecisionCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications,
        ITaskCompletionService taskCompletion)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
        _taskCompletion = taskCompletion;
    }

    public async Task<Result<SubTaskDto>> Handle(
        MakePsiDecisionCommand request,
        CancellationToken cancellationToken)
    {
        var subTask = await _context.SubTasks
            .Include(st => st.Task).ThenInclude(t => t.SubTasks)
            .Include(st => st.Task).ThenInclude(t => t.Stage).ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotFound);

        // ПСИ проводит валидатор задачи (исполнитель ПСИ-подзадачи); Admin — override.
        if (_currentUser.UserId != subTask.AssigneeId && _currentUser.Role != RoleNames.Admin)
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);

        if (subTask.Role != SubTaskRole.MP)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotPsi);

        var task = subTask.Task;

        if (task.Status != TaskStatus.PsiScheduled)
            return Result.Failure<SubTaskDto>(Error.TaskNotPsiScheduled);

        if (subTask.Status != SubTaskStatus.Pending)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotPending);

        // Ссылка на запись ПСИ фиксируется независимо от итога (сессия ПСИ состоялась).
        if (!string.IsNullOrWhiteSpace(request.RecordLink))
            task.SetPsiRecordLink(request.RecordLink);

        if (request.IsApproved)
        {
            subTask.Approve(_currentUser.UserId);

            await _taskCompletion.CompletePsiAsync(task, isMinor: false, cancellationToken);
        }
        else
        {
            var severity = Enum.Parse<SubTaskSeverity>(request.Severity!);
            subTask.AddComment(_currentUser.UserId, request.Comment!, severity);

            if (severity == SubTaskSeverity.Critical)
                await StartPsiReworkAsync(task, cancellationToken);
            else
                // Мелкое замечание ПСИ → этап принят, замечание едет на устранение (B7).
                await _taskCompletion.CompletePsiAsync(task, isMinor: true, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }

    // Критичное замечание ПСИ → задача замещается кругом-допоказом (только ПСИ-подзадача,
    // без 3 ролей). Допоказ проходит тот же цикл дат: рождается в PsiPendingPlanning,
    // РП предлагает даты заново. ПСИ-подзадача создаётся при согласовании дат (ConfirmPsiDates).
    private async Task StartPsiReworkAsync(AcceptanceTask task, CancellationToken ct)
    {
        task.SetHasComments();

        var redo = AcceptanceTask.CreatePsiRework(
            task.StageId, task.CreatedById, task.Id, task.RootTaskId,
            task.ValidatedById!.Value, task.ValidatedAt);
        _context.AcceptanceTasks.Add(redo);

        await _notifications.NotifyPsiPlanningRequestedAsync(redo, ct);
    }
}
