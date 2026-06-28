namespace AcceptanceSystem.Application.Features.Stages.Common;

public sealed record StageDetailDto(
    Guid Id,
    Guid ContractId,
    Guid ContractOwnerId,
    string ContractNumber,
    string SystemName,
    int OrderNumber,
    string Name,
    DateOnly? PlannedDate,
    bool IsCompleted,
    DateTime CreatedAt);
