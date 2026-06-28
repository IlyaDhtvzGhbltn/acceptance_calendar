using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ActivateTasks;

public sealed class ActivateTasksCommandHandler
    : IRequestHandler<ActivateTasksCommand, Result<ActivateTasksResultDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly INotificationTriggerService _notifications;
    private readonly ILogger<ActivateTasksCommandHandler> _logger;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ActivateTasksCommandHandler(
        IApplicationDbContext context,
        INotificationTriggerService notifications,
        ILogger<ActivateTasksCommandHandler> logger,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _notifications = notifications;
        _logger = logger;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<ActivateTasksResultDto>> Handle(
        ActivateTasksCommand request,
        CancellationToken cancellationToken)
    {
        var hasActiveUsers = await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.IsActive, cancellationToken);

        if (!hasActiveUsers)
        {
            _logger.LogWarning("No active users found for task auto-activation");
            return Result.Success(new ActivateTasksResultDto(0, Array.Empty<Guid>()));
        }

        var today = _dateTimeProvider.Today;

        var tasks = await _context.AcceptanceTasks
            .Where(t => t.Status == TaskStatus.Validated
                     && t.PlannedStartDate != null
                     && t.PlannedStartDate <= today)
            .ToListAsync(cancellationToken);

        if (tasks.Count == 0)
            return Result.Success(new ActivateTasksResultDto(0, Array.Empty<Guid>()));

        var activatedIds = new List<Guid>(tasks.Count);

        foreach (var task in tasks)
        {
            task.Activate();
            activatedIds.Add(task.Id);
        }

        await _notifications.NotifyTasksActivatedBatchAsync(tasks, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new ActivateTasksResultDto(activatedIds.Count, activatedIds));
    }
}
