using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Notifications.Commands.SendReminders;

public sealed class SendRemindersCommandHandler
    : IRequestHandler<SendRemindersCommand, Result<SendRemindersResult>>
{
    private readonly IApplicationDbContext _context;
    private readonly IWorkingDayService _workingDayService;
    private readonly INotificationTriggerService _notifications;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SendRemindersCommandHandler(
        IApplicationDbContext context,
        IWorkingDayService workingDayService,
        INotificationTriggerService notifications,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _workingDayService = workingDayService;
        _notifications = notifications;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<SendRemindersResult>> Handle(
        SendRemindersCommand request, CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;
        var todayUtcStart = _dateTimeProvider.UtcNow.Date;

        var t3Date = _workingDayService.AddWorkingDays(today, 3);
        var t1Date = _workingDayService.AddWorkingDays(today, 1);

        var candidateTasks = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.Status == TaskStatus.Approved || t.Status == TaskStatus.Validated || t.Status == TaskStatus.Active)
            .Where(t => t.PlannedStartDate == t3Date || t.PlannedStartDate == t1Date)
            .ToListAsync(cancellationToken);

        if (candidateTasks.Count == 0)
            return Result.Success(new SendRemindersResult(0, 0));

        var sentT3Ids = await GetNotifiedTaskIdsAsync(NotificationKind.ReminderT3, todayUtcStart, cancellationToken);
        var sentT1Ids = await GetNotifiedTaskIdsAsync(NotificationKind.ReminderT1, todayUtcStart, cancellationToken);

        var t3Count = 0;
        var t1Count = 0;

        foreach (var task in candidateTasks)
        {
            if (task.PlannedStartDate == t3Date && !sentT3Ids.Contains(task.Id))
            {
                await _notifications.NotifyReminderT3Async(task, cancellationToken);
                t3Count++;
            }

            if (task.PlannedStartDate == t1Date && !sentT1Ids.Contains(task.Id))
            {
                await _notifications.NotifyReminderT1Async(task, cancellationToken);
                t1Count++;
            }
        }

        if (t3Count > 0 || t1Count > 0)
            await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new SendRemindersResult(t3Count, t1Count));
    }

    // Дедуп по колонке TaskId. Проекция nullable-колонки транслируется, null-фильтр и unwrap — клиентски.
    private async Task<HashSet<Guid>> GetNotifiedTaskIdsAsync(
        NotificationKind kind, DateTime since, CancellationToken cancellationToken)
    {
        var ids = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.Kind == kind && n.CreatedAt >= since)
            .Select(n => n.TaskId)
            .ToListAsync(cancellationToken);

        return ids.Where(id => id.HasValue).Select(id => id!.Value).ToHashSet();
    }
}
