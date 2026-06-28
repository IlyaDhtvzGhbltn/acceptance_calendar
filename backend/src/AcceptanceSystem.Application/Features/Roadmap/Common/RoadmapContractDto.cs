namespace AcceptanceSystem.Application.Features.Roadmap.Common;

public sealed record RoadmapContractDto(
    Guid Id,
    string ContractNumber,
    string SystemName,
    string Kind,
    string OwnerName,
    DateOnly? EarliestDate,
    DateOnly? LatestDate,
    IReadOnlyList<RoadmapTaskDto> Tasks);
