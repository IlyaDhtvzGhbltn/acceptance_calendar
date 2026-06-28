namespace AcceptanceSystem.Application.Features.Roadmap.Common;

public sealed record RoadmapDto(
    IReadOnlyList<RoadmapContractDto> Contracts);
