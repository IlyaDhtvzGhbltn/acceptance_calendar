using AcceptanceSystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Common.Services;

internal sealed class SlotBlockingService(
    IApplicationDbContext context,
    IWorkingDayService workingDayService) : ISlotBlockingService
{
    // Psi-статусы здесь ОТСУТСТВУЮТ намеренно: у ПСИ собственные PsiStartDate/PsiEndDate, слоты не
    // блокирующие. CommentsReview блокирует — переходное состояние активной задачи (МП проверяет
    // легитимность замечаний), её PlannedStartDate/EndDate всё ещё заняты.
    private static readonly TaskStatus[] BlockingStatuses =
    [
        TaskStatus.PendingValidation,
        TaskStatus.Approved,
        TaskStatus.Validated,
        TaskStatus.Active,
        TaskStatus.CommentsReview,
        TaskStatus.HasComments,
        TaskStatus.Completed
    ];

    public async Task<bool> IsSlotAvailableAsync(
        DateOnly startDate, DateOnly endDate, Guid? excludeTaskId, CancellationToken ct)
    {
        var tasks = await LoadTasksInRangeAsync(startDate, endDate, ct);

        foreach (var task in tasks)
        {
            if (excludeTaskId.HasValue && task.Id == excludeTaskId.Value)
                continue;

            var existingBlockStart = workingDayService.SubtractWorkingDays(task.PlannedStartDate!.Value, 3);
            var existingBlockEnd = workingDayService.AddWorkingDays(task.PlannedEndDate!.Value, 3);

            if (startDate <= existingBlockEnd && existingBlockStart <= endDate)
                return false;
        }

        return true;
    }

    public async Task<IReadOnlyList<(DateOnly BlockStart, DateOnly BlockEnd, Guid TaskId)>> GetBlockedRangesAsync(
        DateOnly from, DateOnly to, CancellationToken ct)
    {
        var tasks = await LoadTasksInRangeAsync(from, to, ct);

        return tasks
            .Select(t => (
                BlockStart: workingDayService.SubtractWorkingDays(t.PlannedStartDate!.Value, 3),
                BlockEnd: workingDayService.AddWorkingDays(t.PlannedEndDate!.Value, 3),
                t.Id))
            .ToList();
    }

    private async Task<List<Domain.Entities.AcceptanceTask>> LoadTasksInRangeAsync(
        DateOnly rangeStart, DateOnly rangeEnd, CancellationToken ct)
    {
        // ±3 рабочих дня в долгие праздники (например, 1–8 января) растягиваются до ~10 календарных.
        var dbStart = rangeStart.AddDays(-14);
        var dbEnd = rangeEnd.AddDays(14);

        return await context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.DeletedAt == null)
            .Where(t => BlockingStatuses.Contains(t.Status))
            // Задачи без назначенных дат (ещё не согласованы) слоты не блокируют.
            .Where(t => t.PlannedStartDate != null && t.PlannedEndDate != null)
            .Where(t => t.PlannedStartDate <= dbEnd && t.PlannedEndDate >= dbStart)
            .ToListAsync(ct);
    }
}
