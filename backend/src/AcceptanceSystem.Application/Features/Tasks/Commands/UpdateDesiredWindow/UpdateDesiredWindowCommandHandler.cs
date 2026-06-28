using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.UpdateDesiredWindow;

public sealed class UpdateDesiredWindowCommandHandler
    : IRequestHandler<UpdateDesiredWindowCommand, Result<TaskDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IWorkingDayService _workingDays;

    public UpdateDesiredWindowCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IWorkingDayService workingDays)
    {
        _context = context;
        _currentUser = currentUser;
        _workingDays = workingDays;
    }

    public async Task<Result<TaskDto>> Handle(
        UpdateDesiredWindowCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks
            .Include(t => t.Stage)
                .ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<TaskDto>(Error.TaskNotFound);

        if (_currentUser.Role == RoleNames.RP && task.Stage.Contract.OwnerId != _currentUser.UserId)
            return Result.Failure<TaskDto>(Error.TaskAccessDenied);

        // Пожелание правится только до согласования; после Approve оно историческое.
        if (task.Status is not (TaskStatus.PendingValidation or TaskStatus.ValidationRejected))
            return Result.Failure<TaskDto>(Error.TaskCannotModify);

        // Границы окна — рабочие дни (пожелание, слоты не блокирует). Очистка (null) не проверяется.
        if (request.DesiredStartDate.HasValue && request.DesiredEndDate.HasValue)
        {
            if (!_workingDays.IsWorkingDay(request.DesiredStartDate.Value)
                || !_workingDays.IsWorkingDay(request.DesiredEndDate.Value))
                return Result.Failure<TaskDto>(Error.TaskSlotNotWorkingDay);
        }

        task.UpdateDesiredWindow(request.DesiredStartDate, request.DesiredEndDate);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectTaskDtoAsync(task.Id, cancellationToken));
    }
}
