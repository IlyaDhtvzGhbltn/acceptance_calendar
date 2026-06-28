using AcceptanceSystem.Application.Common.Extensions;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ReassignSubTask;

public sealed class ReassignSubTaskCommandHandler
    : IRequestHandler<ReassignSubTaskCommand, Result<SubTaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;

    public ReassignSubTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        INotificationTriggerService notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _notifications = notifications;
    }

    public async Task<Result<SubTaskDto>> Handle(
        ReassignSubTaskCommand request,
        CancellationToken cancellationToken)
    {
        var subTask = await _context.SubTasks
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotFound);

        if (!await IsAuthorizedToReassignAsync(subTask, cancellationToken))
            return Result.Failure<SubTaskDto>(Error.SubTaskAccessDenied);

        if (subTask.Status != SubTaskStatus.Pending)
            return Result.Failure<SubTaskDto>(Error.SubTaskNotPending);

        var assignee = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == request.NewAssigneeId && u.IsActive, cancellationToken);

        if (assignee is null)
            return Result.Failure<SubTaskDto>(Error.SubTaskAssigneeNotFound);

        if (subTask.Role.ToUserRole() != assignee.Role)
            return Result.Failure<SubTaskDto>(Error.SubTaskAssigneeRoleMismatch);

        // Назначение на текущего исполнителя — ничего не меняем: без ложной записи аудита и
        // самоуведомления (лид присутствует в списке исполнителей своей роли и мог выбрать себя).
        if (subTask.AssigneeId == request.NewAssigneeId)
            return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));

        subTask.Reassign(request.NewAssigneeId);

        // Новый исполнитель узнаёт о подзадаче так же, как при ручном доборе (AddSubTask).
        await _notifications.NotifySubTasksCreatedBatchAsync(new[] { subTask }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskDtoAsync(subTask.Id, cancellationToken));
    }

    // Переназначать вправе МП/Админ (любая подзадача) и лид той же роли — раздаёт работу
    // внутри своей команды. ПСИ-подзадача (Role=MP) лиду недоступна: его роль ≠ MP.
    private async Task<bool> IsAuthorizedToReassignAsync(SubTask subTask, CancellationToken ct)
    {
        if (_currentUser.Role is RoleNames.MP or RoleNames.Admin)
            return true;

        var actor = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUser.UserId && u.IsActive, ct);

        return actor is { IsLead: true } && subTask.Role.ToUserRole() == actor.Role;
    }
}
