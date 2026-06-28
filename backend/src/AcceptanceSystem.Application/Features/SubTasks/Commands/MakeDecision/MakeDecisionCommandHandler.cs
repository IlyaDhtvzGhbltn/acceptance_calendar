using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.MakeDecision;

public sealed class MakeDecisionCommandHandler
    : IRequestHandler<MakeDecisionCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly ITaskCompletionService _taskCompletion;

    public MakeDecisionCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        ITaskCompletionService taskCompletion)
    {
        _context = context;
        _currentUser = currentUser;
        _taskCompletion = taskCompletion;
    }

    public async Task<Result<SubTaskDto>> Handle(
        MakeDecisionCommand request,
        CancellationToken cancellationToken)
    {
        var subTask = await _context.SubTasks
            .Include(st => st.Task).ThenInclude(t => t.SubTasks)
            .Include(st => st.Task).ThenInclude(t => t.Stage).ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotFound);

        // ПСИ-подзадачу (Role=MP) решает только MakePsiDecision; обычный путь её не обрабатывает —
        // иначе благоприятная развилка TryAutoCompleteTaskAsync упала бы на статусе PsiScheduled.
        if (subTask.Role == SubTaskRole.MP)
            return Result.Failure<SubTaskDto>(Error.SubTaskIsPsi);

        if (_currentUser.UserId != subTask.AssigneeId && _currentUser.Role != RoleNames.Admin)
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);

        // Гейт: до финализации (МП прошёл шаг «Назначение подзадач») задача ещё Approved —
        // исполнитель не может выносить решение.
        if (subTask.Task.Status == TaskStatus.Approved)
            return Result.Failure<SubTaskDto>(Error.SubTaskTaskNotReady);

        if (subTask.Status != SubTaskStatus.Pending)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotPending);

        if (request.IsApproved)
        {
            subTask.Approve(_currentUser.UserId);
        }
        else
        {
            // Замечание не уходит в круг сразу: легитимность проверит МП, когда все подзадачи
            // решены и задача перейдёт в CommentsReview (уведомление МП — в TaskCompletionService).
            var severity = Enum.Parse<SubTaskSeverity>(request.Severity!);
            subTask.AddComment(_currentUser.UserId, request.Comment!, severity);
        }

        await _taskCompletion.TryAutoCompleteTaskAsync(subTask.Task, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }
}
