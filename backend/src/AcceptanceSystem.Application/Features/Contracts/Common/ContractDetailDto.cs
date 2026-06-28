using AcceptanceSystem.Application.Features.Stages.Common;

namespace AcceptanceSystem.Application.Features.Contracts.Common;

public sealed record ContractDetailDto(
    Guid Id,
    string Number,
    string? EisLink,
    string SystemName,
    string Kind,
    string Status,
    Guid OwnerId,
    string OwnerName,
    IReadOnlyList<StageDto> Stages,
    DateTime CreatedAt);
