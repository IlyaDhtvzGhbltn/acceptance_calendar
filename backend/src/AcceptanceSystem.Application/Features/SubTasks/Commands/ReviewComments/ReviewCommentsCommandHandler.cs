using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ReviewComments;

public sealed class ReviewCommentsCommandHandler
    : IRequestHandler<ReviewCommentsCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly ITaskCompletionService _taskCompletion;

    public ReviewCommentsCommandHandler(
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

    public async Task<Result<TaskDto>> Handle(
        ReviewCommentsCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        var task = await _context.AcceptanceTasks
            .Include(t => t.SubTasks)
            .Include(t => t.Stage).ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        if (task.Status != TaskStatus.CommentsReview)
            return Result.Failure<TaskDto>(Error.TaskNotInCommentsReview);

        // Вердикты применяем только к подзадачам с замечаниями этой задачи; подтверждение —
        // замечание остаётся, снятие → подзадача Approved + уведомление исполнителю.
        var commentedById = task.SubTasks
            .Where(st => st.Status == SubTaskStatus.HasComments)
            .ToDictionary(st => st.Id);

        // Проверка легитимности — контролируемое решение: каждое замечание должно получить
        // вердикт, иначе неполная проверка тихо завершила бы задачу/отправила в круг.
        var verdictIds = request.Verdicts.Select(v => v.SubTaskId).ToHashSet();
        if (commentedById.Keys.Any(id => !verdictIds.Contains(id)))
            return Result.Failure<TaskDto>(Error.CommentVerdictsIncomplete);

        foreach (var verdict in request.Verdicts)
        {
            if (verdict.IsLegitimate
                || !commentedById.TryGetValue(verdict.SubTaskId, out var subTask))
                continue;

            subTask.DismissComment(_currentUser.UserId, verdict.DismissalReason!);

            await _notifications.NotifySubTaskCommentDismissedAsync(subTask, cancellationToken);
        }

        await _taskCompletion.ResolveCommentsReviewAsync(task, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
