namespace AcceptanceSystem.Application.Features.Roadmap.Common;

// Один бар на таймлайне = одна приёмка (включая круги доработки и ПСИ-допоказы).
// IsRework/IsPsiRound помечают круги, чтобы фронт отличал их подписью.
public sealed record RoadmapTaskDto(
    Guid Id,
    Guid ContractId,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsFinalDate,
    int StageNumber,
    bool IsPsiRound,
    bool IsRework);
