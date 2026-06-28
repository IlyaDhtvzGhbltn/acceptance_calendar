using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ConfirmMinorResolved;

public sealed class ConfirmMinorResolvedCommandHandler
    : IRequestHandler<ConfirmMinorResolvedCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public ConfirmMinorResolvedCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<SubTaskDto>> Handle(
        ConfirmMinorResolvedCommand request,
        CancellationToken cancellationToken)
    {
        var subTask = await _context.SubTasks
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotFound);

        // Подтверждает устранение исполнитель-автор замечания (исполнитель подзадачи); Admin — override.
        if (_currentUser.UserId != subTask.AssigneeId && _currentUser.Role != RoleNames.Admin)
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);

        // Подтверждать можно только мелкое замечание, на которое РП уже ответил.
        if (subTask.Status != SubTaskStatus.HasComments
            || subTask.Severity != SubTaskSeverity.Minor
            || subTask.RemediationState != RemediationState.AnsweredByRp)
            return Result.Failure<SubTaskDto>(Error.MinorCommentNotAnswered);

        subTask.ConfirmMinorResolved();

        // Устранение ждёт финальной приёмки МП/Админа (DecideMinorRemediation); ГК закроется
        // только после приёмки. Уведомляем МП и админов вынести решение.
        await _notifications.NotifyMinorRemediationPendingDecisionAsync(subTask, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }
}
