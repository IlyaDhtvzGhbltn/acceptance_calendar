namespace AcceptanceSystem.Application.Common.Interfaces;

public interface ISlotBlockingService
{
    Task<bool> IsSlotAvailableAsync(DateOnly startDate, DateOnly endDate, Guid? excludeTaskId, CancellationToken ct);
    Task<IReadOnlyList<(DateOnly BlockStart, DateOnly BlockEnd, Guid TaskId)>> GetBlockedRangesAsync(DateOnly from, DateOnly to, CancellationToken ct);
}
