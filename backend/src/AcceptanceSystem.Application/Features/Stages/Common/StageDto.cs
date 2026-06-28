namespace AcceptanceSystem.Application.Features.Stages.Common;

public sealed record StageDto(
    Guid Id,
    Guid ContractId,
    int OrderNumber,
    string Name,
    DateOnly? PlannedDate,
    bool IsCompleted,
    DateTime CreatedAt)
{
    // Незакрытые мелкие замечания этапа (Severity=Minor, RemediationState != Accepted) — ровно те,
    // что держат закрытие ГК. Init: заполняется только списком этапов (GetStagesByContract), проекция детали ГК не правится.
    public int OpenMinorCommentsCount { get; init; }
}
