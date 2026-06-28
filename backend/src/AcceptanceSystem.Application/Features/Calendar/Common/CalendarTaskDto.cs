namespace AcceptanceSystem.Application.Features.Calendar.Common;

public sealed record CalendarTaskDto(
    Guid Id,
    Guid StageId,
    string ContractNumber,
    string SystemName,
    string StageName,
    DateOnly PlannedStartDate,
    DateOnly PlannedEndDate,
    string Status,
    string CreatedByName,
    bool IsFinalDate,
    bool IsOwner);
