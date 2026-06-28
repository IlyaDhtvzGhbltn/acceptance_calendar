using AcceptanceSystem.Application.Common.Extensions;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SubTaskStatus = AcceptanceSystem.Domain.Enums.SubTaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ApproveTask;

public sealed class ApproveTaskCommandHandler
    : IRequestHandler<ApproveTaskCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly IWorkingDayService _workingDays;

    public ApproveTaskCommandHandler(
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
        ApproveTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        var task = await _context.AcceptanceTasks
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        // Даты должны быть рабочими днями (жёстко). Буфер ±3 дня не блокирует —
        // МП/Админ видит календарь и при необходимости ставит задачи вплотную.
        if (!_workingDays.IsWorkingDay(request.PlannedStartDate)
            || !_workingDays.IsWorkingDay(request.PlannedEndDate))
            return Result.Failure<TaskDto>(Error.TaskSlotNotWorkingDay);

        // Свежая задача автогенерирует подзадачи по дефолт-шаблонам с лидами — до утверждения
        // убеждаемся, что дефолт-шаблоны настроены и у каждой требуемой роли есть активный лид.
        if (task.ParentTaskId is null)
        {
            var prereqCheck = await EnsureFirstRoundPrerequisitesAsync(cancellationToken);
            if (prereqCheck.IsFailure)
                return Result.Failure<TaskDto>(prereqCheck.Error);
        }

        task.Approve(_currentUser.UserId, request.PlannedStartDate, request.PlannedEndDate);

        await _notifications.NotifyTaskApprovedAsync(task, cancellationToken);

        // Подзадачи создаются сразу (статус Pending), но задача остаётся Approved:
        // активация и уведомление исполнителей — на шаге «Назначение подзадач» (финализация).
        if (task.ParentTaskId.HasValue)
            await CreateReworkSubTasksAsync(task, cancellationToken);
        else
            await CreateDefaultSubTasksAsync(task, cancellationToken);

        await _notifications.NotifyTaskApprovedNeedsSubTasksAsync(task, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }

    // Первый круг: по одной подзадаче на каждый дефолт-шаблон, исполнитель — лид роли.
    private async Task CreateDefaultSubTasksAsync(AcceptanceTask task, CancellationToken ct)
    {
        var defaults = await _context.SubTaskTemplates.AsNoTracking()
            .Where(t => t.IsDefault)
            .OrderBy(t => t.Role).ThenBy(t => t.Title)
            .Select(t => new { t.Role, t.Title })
            .ToListAsync(ct);

        var leadByRole = await _context.Users.AsNoTracking()
            .Where(u => u.IsLead && u.IsActive)
            .ToDictionaryAsync(u => u.Role, u => u.Id, ct);

        foreach (var template in defaults)
        {
            var assigneeId = leadByRole[template.Role.ToUserRole()];
            AddSubTask(SubTask.Create(task.Id, template.Role, assigneeId, template.Title));
        }
    }

    // Круг доработки: копия только КРИТИЧЕСКИХ подзадач родителя, исполнитель — прежний. Мелкие
    // замечания в круг не едут — остаются на родителе и устраняются через RemediationState. Круг
    // возникает лишь при ≥1 критическом → фильтр всегда даёт ≥1 подзадачу (инвариант «Approved ⇒ подзадачи»).
    private async Task CreateReworkSubTasksAsync(AcceptanceTask task, CancellationToken ct)
    {
        var parentSubTasks = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.TaskId == task.ParentTaskId
                         && st.Status == SubTaskStatus.HasComments
                         && st.Severity == SubTaskSeverity.Critical)
            .ToListAsync(ct);

        foreach (var parentSub in parentSubTasks)
            AddSubTask(SubTask.CreateRework(
                task.Id, parentSub.Role, parentSub.AssigneeId, parentSub.Title, parentSub.Id));
    }

    private void AddSubTask(SubTask subTask)
    {
        _context.SubTasks.Add(subTask);
    }

    // Предусловия автосоздания первого круга: настроены дефолт-шаблоны и у каждой требуемой
    // роли есть активный лид. Любой пробел — fail-fast до Approve (инвариант «Approved ⇒ подзадачи»).
    private async Task<Result> EnsureFirstRoundPrerequisitesAsync(CancellationToken ct)
    {
        var requiredRoles = await _context.SubTaskTemplates.AsNoTracking()
            .Where(t => t.IsDefault)
            .Select(t => t.Role)
            .Distinct()
            .ToListAsync(ct);

        // Нет шаблонов → автосоздание молча даст 0 подзадач, задача застрянет в Approved.
        if (requiredRoles.Count == 0)
            return Result.Failure(Error.NoDefaultSubTaskTemplates);

        var leadUserRoles = await _context.Users.AsNoTracking()
            .Where(u => u.IsLead && u.IsActive)
            .Select(u => u.Role)
            .ToListAsync(ct);

        foreach (var role in requiredRoles)
            if (!leadUserRoles.Contains(role.ToUserRole()))
                return Result.Failure(Error.RoleLeadMissing);

        return Result.Success();
    }
}
