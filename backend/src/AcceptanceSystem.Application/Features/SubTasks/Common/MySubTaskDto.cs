namespace AcceptanceSystem.Application.Features.SubTasks.Common;

public sealed record MySubTaskDto(
    Guid Id,
    Guid TaskId,
    string Role,
    string Title,
    string Status,
    string? Comment,
    string? DecidedByName,
    DateTime? DecidedAt,
    DateTime CreatedAt,
    string ContractNumber,
    string SystemName,
    string StageName,
    string TaskStatus,
    DateOnly? TaskPlannedStartDate,
    DateOnly? TaskPlannedEndDate);
