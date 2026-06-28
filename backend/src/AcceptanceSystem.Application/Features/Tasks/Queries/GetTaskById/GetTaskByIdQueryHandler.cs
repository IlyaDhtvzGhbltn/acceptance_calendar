using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskById;

public sealed class GetTaskByIdQueryHandler
    : IRequestHandler<GetTaskByIdQuery, Result<TaskDetailDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetTaskByIdQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<TaskDetailDto>> Handle(
        GetTaskByIdQuery request,
        CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks.AsNoTracking()
            .Include(t => t.Stage).ThenInclude(s => s.Contract)
            .Include(t => t.CreatedBy)
            .Include(t => t.ValidatedBy)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDetailDto>(Error.TaskNotFound);

        // Активный круг-потомок (отменённый круг слот освобождает и потомком не считается).
        var childTaskId = await _context.AcceptanceTasks
            .Where(t => t.ParentTaskId == task.Id && t.Status != TaskStatus.Cancelled)
            .Select(t => (Guid?)t.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var chain = await BuildChainAsync(task, cancellationToken);

        var role = _currentUser.Role;
        var userId = _currentUser.UserId;

        if (role == RoleNames.RP)
        {
            if (task.Stage.Contract.OwnerId != userId)
                return Result.Failure<TaskDetailDto>(Error.TaskAccessDenied);

            // РП видит замечания подзадач со статусом HasComments, а не сами подзадачи.
            var comments = await _context.SubTasks.AsNoTracking()
                .Where(st => st.TaskId == task.Id && st.Status == SubTaskStatus.HasComments)
                .OrderBy(st => st.CreatedAt)
                .Select(st => new TaskCommentDto(
                    st.Role.ToString(), st.Assignee.FullName, st.Comment!,
                    st.Id,
                    st.Severity != null ? st.Severity.ToString() : null,
                    st.RemediationState != null ? st.RemediationState.ToString() : null,
                    st.RemediationResponse))
                .ToListAsync(cancellationToken);

            return Result.Success(BuildDetailDto(task, childTaskId, null, comments, chain));
        }

        if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var subTasks = await _context.SubTasks.AsNoTracking()
                .Where(st => st.TaskId == task.Id && st.AssigneeId == userId)
                .ProjectSubTaskDtos(_context)
                .ToListAsync(cancellationToken);

            if (subTasks.Count == 0)
                return Result.Failure<TaskDetailDto>(Error.TaskAccessDenied);

            var subTasksWithHistory = await AttachExecutorHistoryAsync(
                task, userId, subTasks, cancellationToken);

            return Result.Success(BuildDetailDto(task, childTaskId, subTasksWithHistory, null, chain));
        }

        // МП/Админ: полная детализация со всеми подзадачами.
        {
            var subTasks = await _context.SubTasks.AsNoTracking()
                .Where(st => st.TaskId == task.Id)
                .ProjectSubTaskDtos(_context)
                .ToListAsync(cancellationToken);

            return Result.Success(BuildDetailDto(task, childTaskId, subTasks, null, chain));
        }
    }

    // Активная цепочка доработок: задачи одного RootTaskId без отменённых, по CreatedAt.
    // Пусто для одиночной задачи без доработок — фронт виджет цепочки не рисует.
    private async Task<IReadOnlyList<TaskChainItemDto>> BuildChainAsync(
        Domain.Entities.AcceptanceTask task, CancellationToken ct)
    {
        var chainTasks = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.RootTaskId == task.RootTaskId && t.Status != TaskStatus.Cancelled)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new { t.Id, t.Status, t.PlannedStartDate, t.PlannedEndDate, t.CreatedAt })
            .ToListAsync(ct);

        if (chainTasks.Count <= 1)
            return [];

        return chainTasks
            .Select((t, index) => new TaskChainItemDto(
                t.Id, index, TaskChainResolver.ReworkLabel(index),
                t.Status.ToString(), t.PlannedStartDate, t.PlannedEndDate,
                t.CreatedAt, t.Id == task.Id))
            .ToList();
    }

    // История проверок исполнителя: предыдущие итерации его подзадач в цепочке доработок
    // (предки по ParentSubTaskId из задач того же RootTaskId).
    private async Task<IReadOnlyList<SubTaskDto>> AttachExecutorHistoryAsync(
        Domain.Entities.AcceptanceTask task, Guid userId,
        IReadOnlyList<SubTaskDto> subTasks, CancellationToken ct)
    {
        var chainTaskIds = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.RootTaskId == task.RootTaskId && t.Status != TaskStatus.Cancelled)
            .OrderBy(t => t.CreatedAt)
            .Select(t => t.Id)
            .ToListAsync(ct);

        // Один круг — предков нет, история пуста.
        if (chainTaskIds.Count <= 1)
            return subTasks;

        var reworkLabelByTaskId = new Dictionary<Guid, string>();
        for (var i = 0; i < chainTaskIds.Count; i++)
            reworkLabelByTaskId[chainTaskIds[i]] = TaskChainResolver.ReworkLabel(i);

        var nodes = await _context.SubTasks.AsNoTracking()
            .Where(st => chainTaskIds.Contains(st.TaskId) && st.AssigneeId == userId)
            .Select(st => new SubTaskHistoryNode(
                st.Id, st.ParentSubTaskId, st.TaskId,
                st.Status.ToString(), st.Comment,
                st.Severity != null ? st.Severity.ToString() : null,
                st.DismissalReason,
                st.DecidedBy != null ? st.DecidedBy.FullName : null,
                st.DecidedAt, st.CreatedAt)
            {
                Attachments = _context.SubTaskAttachmentLinks
                    .Where(l => l.SubTaskId == st.Id)
                    .Select(AttachmentQueryExtensions.LinkedAttachmentProjection)
                    .ToList()
            })
            .ToListAsync(ct);

        var historyById = SubTaskQueryExtensions.BuildHistoryChains(nodes, reworkLabelByTaskId);

        return subTasks
            .Select(s => historyById.TryGetValue(s.Id, out var history)
                ? s with { History = history }
                : s)
            .ToList();
    }

    private static TaskDetailDto BuildDetailDto(
        Domain.Entities.AcceptanceTask task,
        Guid? childTaskId,
        IReadOnlyList<SubTaskDto>? subTasks,
        IReadOnlyList<TaskCommentDto>? comments,
        IReadOnlyList<TaskChainItemDto> chain) =>
        new(
            task.Id, task.StageId, task.Stage.ContractId,
            task.Stage.Contract.Number, task.Stage.Contract.SystemName,
            task.Stage.Contract.Kind.ToString(), task.Stage.Name,
            task.PlannedStartDate, task.PlannedEndDate,
            task.DesiredStartDate, task.DesiredEndDate, task.ActualEndDate,
            task.IsFinalDate, task.Status.ToString(), task.RejectionComment,
            task.CreatedById, task.CreatedBy.FullName,
            task.ValidatedBy?.FullName,
            task.ValidatedAt,
            task.ParentTaskId, task.RootTaskId, task.CreatedAt,
            task.Stage.Contract.OwnerId,
            childTaskId, subTasks, comments)
        {
            PsiStartDate = task.PsiStartDate,
            PsiEndDate = task.PsiEndDate,
            IsPsiRound = task.IsPsiRound,
            PsiRecordLink = task.PsiRecordLink,
            ValidatedById = task.ValidatedById,
            Chain = chain
        };
}
