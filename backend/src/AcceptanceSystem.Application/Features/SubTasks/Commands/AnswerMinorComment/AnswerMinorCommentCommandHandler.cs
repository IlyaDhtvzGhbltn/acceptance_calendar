using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.AnswerMinorComment;

public sealed class AnswerMinorCommentCommandHandler
    : IRequestHandler<AnswerMinorCommentCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public AnswerMinorCommentCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<SubTaskDto>> Handle(
        AnswerMinorCommentCommand request,
        CancellationToken cancellationToken)
    {
        var subTask = await _context.SubTasks
            .Include(st => st.Task).ThenInclude(t => t.Stage).ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotFound);

        // Ответ на мелкое замечание — действие РП-владельца ГК; Admin — override, прочие нет.
        if (_currentUser.Role == RoleNames.RP)
        {
            if (subTask.Task.Stage.Contract.OwnerId != _currentUser.UserId)
                return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);
        }
        else if (_currentUser.Role != RoleNames.Admin)
        {
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);
        }

        // Отвечать можно только на открытое мелкое замечание (Open или повторно AnsweredByRp).
        if (subTask.Status != SubTaskStatus.HasComments
            || subTask.Severity != SubTaskSeverity.Minor
            || subTask.RemediationState is not (RemediationState.Open or RemediationState.AnsweredByRp))
            return Result.Failure<SubTaskDto>(Error.MinorCommentNotOpen);

        subTask.AnswerMinorComment(request.Response);

        // Автор замечания (исполнитель) должен подтвердить устранение — уведомляем его.
        await _notifications.NotifyMinorCommentAnsweredAsync(subTask, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }
}
