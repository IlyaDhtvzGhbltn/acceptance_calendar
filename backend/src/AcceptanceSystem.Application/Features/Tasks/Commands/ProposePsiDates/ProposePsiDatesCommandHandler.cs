using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ProposePsiDates;

public sealed class ProposePsiDatesCommandHandler
    : IRequestHandler<ProposePsiDatesCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationTriggerService _notifications;
    private readonly IWorkingDayService _workingDays;

    public ProposePsiDatesCommandHandler(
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
        ProposePsiDatesCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks
            .Include(t => t.Stage)
                .ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        // Предложить даты ПСИ может РП-владелец ГК, а также МП/Админ.
        if (_currentUser.Role == RoleNames.RP)
        {
            if (task.Stage.Contract.OwnerId != _currentUser.UserId)
                return Result.Failure<TaskDto>(Error.TaskAccessDenied);
        }
        else if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
        {
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);
        }

        if (task.Status is not (TaskStatus.PsiPendingPlanning or TaskStatus.PsiDatesPendingValidation))
            return Result.Failure<TaskDto>(Error.TaskNotInPsiPlanning);

        // Даты ПСИ — рабочие дни (как окно-пожелание РП); слоты не блокируют.
        if (!_workingDays.IsWorkingDay(request.PsiStartDate)
            || !_workingDays.IsWorkingDay(request.PsiEndDate))
            return Result.Failure<TaskDto>(Error.TaskSlotNotWorkingDay);

        task.ProposePsiDates(request.PsiStartDate, request.PsiEndDate);

        await _notifications.NotifyPsiDatesProposedAsync(task, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
