using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ConfirmPsiDates;

public sealed class ConfirmPsiDatesCommandHandler
    : IRequestHandler<ConfirmPsiDatesCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public ConfirmPsiDatesCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<TaskDto>> Handle(
        ConfirmPsiDatesCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        var task = await _context.AcceptanceTasks
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        if (task.Status != TaskStatus.PsiDatesPendingValidation)
            return Result.Failure<TaskDto>(Error.TaskNotInPsiDatesValidation);

        // Исполнитель ПСИ — валидатор задачи (заполнен при Approve / скопирован в круг-допоказ).
        if (task.ValidatedById is null)
            return Result.Failure<TaskDto>(Error.TaskNotPsiScheduled);

        task.ConfirmPsiDates();

        // Одна ПСИ-подзадача (Role=MP) у валидатора; в IsAllRolesAccepted роль MP не входит.
        var title = task.IsPsiRound ? "Проведение ПСИ (допоказ)" : "Проведение ПСИ";
        var psiSubTask = SubTask.Create(task.Id, SubTaskRole.MP, task.ValidatedById.Value, title);
        _context.SubTasks.Add(psiSubTask);

        await _notifications.NotifyPsiScheduledAsync(task, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
