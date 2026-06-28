namespace AcceptanceSystem.Application.Features.Tasks.Common;

public sealed record TaskBoardColumnDto(
    string Status,
    string StatusLabel,
    IReadOnlyList<TaskBoardItemDto> Tasks);

public sealed record TaskBoardItemDto(
    Guid Id,
    string ContractNumber,
    string SystemName,
    string StageName,
    DateOnly? PlannedStartDate,
    DateOnly? PlannedEndDate,
    string Status,
    string CreatedByName,
    Guid? ParentTaskId,
    bool IsAssignedToMe,
    IReadOnlyList<SubTaskSummaryDto> SubTasks);

public sealed record SubTaskSummaryDto(
    Guid Id,
    string Role,
    string AssigneeName,
    string Status,
    string? Comment,
    Guid AssigneeId);
