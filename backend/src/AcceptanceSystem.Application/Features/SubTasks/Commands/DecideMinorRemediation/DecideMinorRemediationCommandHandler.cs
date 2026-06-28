using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.DecideMinorRemediation;

public sealed class DecideMinorRemediationCommandHandler
    : IRequestHandler<DecideMinorRemediationCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly ITaskCompletionService _taskCompletion;

    public DecideMinorRemediationCommandHandler(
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
        DecideMinorRemediationCommand request,
        CancellationToken cancellationToken)
    {
        var subTask = await _context.SubTasks
            .Include(st => st.Task).ThenInclude(t => t.Stage)
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotFound);

        // Финальное решение по устранению выносит МП/Админ (роутинг гейтит политикой; дублируем).
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);

        // Решать можно только мелкое замечание, чьё устранение подтверждено исполнителем (Resolved).
        if (subTask.Status != SubTaskStatus.HasComments
            || subTask.Severity != SubTaskSeverity.Minor
            || subTask.RemediationState != RemediationState.Resolved)
            return Result.Failure<SubTaskDto>(Error.MinorRemediationNotPendingDecision);

        if (request.IsAccepted)
        {
            subTask.AcceptMinorRemediation(_currentUser.UserId);

            await _notifications.NotifyMinorRemediationAcceptedAsync(subTask, cancellationToken);

            // Приёмка последнего открытого мелкого до-закрывает ГК. Гейт исключает текущую
            // подзадачу (её Accepted ещё в памяти) — приёмка и закрытие ГК одним SaveChanges.
            await _taskCompletion.TryCloseContractAfterRemediationAsync(
                subTask.Task.Stage.ContractId, subTask.Id, cancellationToken);
        }
        else
        {
            var ev = subTask.RejectMinorRemediation(_currentUser.UserId, request.RejectionReason);

            // Файлы менеджера к отклонению привязываем к событию-кругу — видны в треде истории подзадачи.
            if (request.AttachmentIds is { Count: > 0 } &&
                !await TaskRoundAttachments.TryLinkToEntryAsync(
                    _context, request.AttachmentIds, AttachmentOwnerType.SubTask, subTask.Id,
                    ev.Id, cancellationToken))
                return Result.Failure<SubTaskDto>(Error.FileNotFound);

            await _notifications.NotifyMinorRemediationRejectedAsync(
                subTask, request.RejectionReason!, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }
}
