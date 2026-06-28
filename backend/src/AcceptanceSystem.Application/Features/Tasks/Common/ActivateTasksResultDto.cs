namespace AcceptanceSystem.Application.Features.Tasks.Common;

public sealed record ActivateTasksResultDto(int ActivatedCount, IReadOnlyList<Guid> TaskIds);
