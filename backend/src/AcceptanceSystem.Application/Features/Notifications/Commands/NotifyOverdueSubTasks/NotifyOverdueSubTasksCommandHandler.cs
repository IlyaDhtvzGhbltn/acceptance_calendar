using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SubTaskStatus = AcceptanceSystem.Domain.Enums.SubTaskStatus;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Notifications.Commands.NotifyOverdueSubTasks;

// Суточный детект просрочки подзадач: Deadline < today у Pending-подзадачи на активной задаче.
// Уведомляем МП и администратора однократно на подзадачу (дедуп по колонке Notification.SubTaskId).
public sealed class NotifyOverdueSubTasksCommandHandler
    : IRequestHandler<NotifyOverdueSubTasksCommand, Result<NotifyOverdueSubTasksResult>>
{
    private readonly IApplicationDbContext _context;
    private readonly INotificationTriggerService _notifications;
    private readonly IDateTimeProvider _dateTimeProvider;

    public NotifyOverdueSubTasksCommandHandler(
        IApplicationDbContext context,
        INotificationTriggerService notifications,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _notifications = notifications;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<NotifyOverdueSubTasksResult>> Handle(
        NotifyOverdueSubTasksCommand request, CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;

        // Только активные задачи: на Cancelled/Validated/HasComments подзадача может остаться
        // Pending, но просрочка там нерелевантна (см. CancelTaskCommandHandler — каскада нет).
        var overdue = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.Status == SubTaskStatus.Pending
                && st.Deadline != null
                && st.Deadline < today
                && st.Task.Status == TaskStatus.Active)
            .ToListAsync(cancellationToken);

        if (overdue.Count == 0)
            return Result.Success(new NotifyOverdueSubTasksResult(0));

        // Граница выборки: просрочка не отправлялась раньше дедлайна — сканируем не всю историю,
        // а от минимального дедлайна кандидатов. CreatedAt в UTC, Deadline в бизнес-tz; запас −1 день
        // корректен при любом знаке оффсета (уведомление создаётся в день today_tz >= Deadline+1,
        // его CreatedAt всегда ≥ Deadline−1).
        var minDeadlineUtc = overdue.Min(st => st.Deadline!.Value)
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddDays(-1);

        // Дедуп опирается на то, что уведомления не удаляются (soft-delete к ним не применяется);
        // иначе снятое уведомление дало бы повторную отправку. Тот же контракт у SendReminders.
        // Ключ дедупа — колонка SubTaskId; проекция nullable-колонки транслируется, null-фильтр и unwrap — клиентски.
        var notifiedSubTaskIds = await _context.Notifications
            .AsNoTracking()
            .Where(n => n.Kind == NotificationKind.SubTaskOverdue && n.CreatedAt >= minDeadlineUtc)
            .Select(n => n.SubTaskId)
            .ToListAsync(cancellationToken);

        var alreadyNotified = notifiedSubTaskIds.Where(id => id.HasValue).Select(id => id!.Value).ToHashSet();

        var toNotify = overdue.Where(st => !alreadyNotified.Contains(st.Id)).ToList();

        if (toNotify.Count > 0)
        {
            await _notifications.NotifySubTasksOverdueBatchAsync(toNotify, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(new NotifyOverdueSubTasksResult(toNotify.Count));
    }
}
