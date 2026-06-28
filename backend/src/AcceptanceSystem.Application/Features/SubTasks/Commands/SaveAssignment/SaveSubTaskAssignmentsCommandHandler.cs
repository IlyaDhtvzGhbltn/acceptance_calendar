using AcceptanceSystem.Application.Common.Extensions;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.SaveAssignment;

public sealed class SaveSubTaskAssignmentsCommandHandler
    : IRequestHandler<SaveSubTaskAssignmentsCommand, Result<IReadOnlyList<SubTaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SaveSubTaskAssignmentsCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<IReadOnlyList<SubTaskDto>>> Handle(
        SaveSubTaskAssignmentsCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.SubTaskAccessDenied);

        var task = await _context.AcceptanceTasks
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.TaskNotFound);

        if (task.Status is not (TaskStatus.Approved or TaskStatus.Validated or TaskStatus.Active))
            return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.TaskAssignmentNotEditable);

        // На Approved задача переходит в работу — пустой набор подзадач недопустим.
        if (task.Status == TaskStatus.Approved && request.SubTasks.Count == 0)
            return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.SubTaskAssignmentEmpty);

        // Правим только Pending-подзадачи; решённые (Approved/HasComments) не трогаем и не удаляем.
        var pending = await _context.SubTasks
            .Where(st => st.TaskId == task.Id && st.Status == SubTaskStatus.Pending)
            .ToListAsync(cancellationToken);
        var pendingById = pending.ToDictionary(st => st.Id);

        // Драфт с Id обязан указывать на существующую Pending-подзадачу этой задачи.
        var keptIds = new HashSet<Guid>();
        foreach (var draft in request.SubTasks)
            if (draft.Id is { } id)
            {
                if (!pendingById.ContainsKey(id))
                    return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.SubTaskNotFound);
                keptIds.Add(id);
            }

        // Файлы должны быть прикреплены именно к этой задаче.
        var attachmentIds = request.SubTasks.SelectMany(d => d.AttachmentIds).Distinct().ToList();
        if (attachmentIds.Count > 0)
        {
            var validCount = await _context.Attachments.CountAsync(
                a => a.OwnerType == AttachmentOwnerType.Task && a.OwnerId == task.Id
                    && attachmentIds.Contains(a.Id), cancellationToken);

            if (validCount != attachmentIds.Count)
                return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.FileNotFound);
        }

        // Исполнители активны и соответствуют роли подзадачи.
        var assigneeIds = request.SubTasks.Select(d => d.AssigneeId).Distinct().ToList();
        var usersById = await _context.Users
            .Where(u => assigneeIds.Contains(u.Id) && u.IsActive)
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        foreach (var draft in request.SubTasks)
        {
            if (!usersById.TryGetValue(draft.AssigneeId, out var assignee))
                return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.SubTaskAssigneeNotFound);
            if (draft.Role.ToUserRole() != assignee.Role)
                return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.SubTaskAssigneeRoleMismatch);
            if (IsScheduleOutsideWindow(draft.StartDate, draft.Deadline, task))
                return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.SubTaskScheduleOutsideTaskWindow);
        }

        // Текущие связи всех Pending-подзадач — для реконсиляции (оставляемые) и снятия (удаляемые).
        var pendingIds = pending.Select(st => st.Id).ToList();
        var currentLinks = await _context.SubTaskAttachmentLinks
            .Where(l => pendingIds.Contains(l.SubTaskId))
            .ToListAsync(cancellationToken);
        var linksBySubTask = currentLinks
            .GroupBy(l => l.SubTaskId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Pending-подзадачи, отсутствующие в желаемом состоянии, удаляются вместе со связями
        // (soft-delete каскадом не покрывается — снимаем явно, иначе остаются висячие связи).
        foreach (var st in pending.Where(st => !keptIds.Contains(st.Id)))
        {
            st.MarkDeleted();
            _context.SubTasks.Remove(st);
            if (linksBySubTask.TryGetValue(st.Id, out var staleLinks))
                _context.SubTaskAttachmentLinks.RemoveRange(staleLinks);
        }

        var resultSubTasks = new List<SubTask>();
        var newSubTasks = new List<SubTask>();

        foreach (var draft in request.SubTasks)
        {
            SubTask subTask;
            if (draft.Id is { } id)
            {
                subTask = pendingById[id];
                if (subTask.AssigneeId != draft.AssigneeId)
                    subTask.Reassign(draft.AssigneeId);
                subTask.SetSchedule(draft.StartDate, draft.Deadline);
            }
            else
            {
                subTask = SubTask.Create(task.Id, draft.Role, draft.AssigneeId, draft.Title);
                subTask.SetSchedule(draft.StartDate, draft.Deadline);
                _context.SubTasks.Add(subTask);
                newSubTasks.Add(subTask);
            }

            ReconcileAttachments(subTask.Id, draft.AttachmentIds, linksBySubTask.GetValueOrDefault(subTask.Id));
            resultSubTasks.Add(subTask);
        }

        // Переход в работу — только из Approved (первичный чекпоинт). На Validated/Active правка
        // раздачи статус не меняет.
        if (task.Status == TaskStatus.Approved)
        {
            task.MarkValidated();

            if (task.PlannedStartDate <= _dateTimeProvider.Today)
            {
                task.Activate();
                await _notifications.NotifyTaskActivatedAsync(task, cancellationToken);
            }

            await _notifications.NotifySubTasksCreatedBatchAsync(resultSubTasks, cancellationToken);
        }
        else if (newSubTasks.Count > 0)
        {
            // Правка после запуска — уведомляем только исполнителей новых подзадач.
            await _notifications.NotifySubTasksCreatedBatchAsync(newSubTasks, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        var dtos = await _context.ProjectSubTaskDtosForTaskAsync(task.Id, cancellationToken);
        return Result.Success<IReadOnlyList<SubTaskDto>>(dtos);
    }

    // Период подзадачи (если задан) должен укладываться в окно задачи; окно проверяем только
    // когда у задачи есть плановые даты (на Approved/Validated/Active они уже назначены).
    private static bool IsScheduleOutsideWindow(DateOnly? start, DateOnly? end, AcceptanceTask task) =>
        start is { } s && end is { } e
        && task.PlannedStartDate is { } windowStart && task.PlannedEndDate is { } windowEnd
        && (s < windowStart || e > windowEnd);

    // Приводит связи подзадачи к желаемому набору: добавляет недостающие, снимает лишние
    // (Remove → soft-delete через интерсептор; уникальный индекс по живым строкам не нарушается).
    private void ReconcileAttachments(Guid subTaskId, IReadOnlyList<Guid> desiredIds, List<SubTaskAttachmentLink>? current)
    {
        var desired = desiredIds.ToHashSet();
        var currentAttachmentIds = current?.Select(l => l.AttachmentId).ToHashSet() ?? new HashSet<Guid>();

        foreach (var attachmentId in desired)
            if (!currentAttachmentIds.Contains(attachmentId))
                _context.SubTaskAttachmentLinks.Add(SubTaskAttachmentLink.Create(subTaskId, attachmentId));

        if (current is not null)
            foreach (var link in current)
                if (!desired.Contains(link.AttachmentId))
                    _context.SubTaskAttachmentLinks.Remove(link);
    }
}
