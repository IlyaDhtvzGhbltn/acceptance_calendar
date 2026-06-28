namespace AcceptanceSystem.Application.Features.Tasks.Common;

public sealed record TaskDto(
    Guid Id,
    Guid StageId,
    Guid ContractId,
    string ContractNumber,
    string SystemName,
    string StageName,
    DateOnly? PlannedStartDate,
    DateOnly? PlannedEndDate,
    DateOnly? DesiredStartDate,
    DateOnly? DesiredEndDate,
    DateOnly? ActualEndDate,
    bool IsFinalDate,
    string Status,
    string? RejectionComment,
    Guid CreatedById,
    string CreatedByName,
    string? ValidatedByName,
    DateTime? ValidatedAt,
    Guid? ParentTaskId,
    Guid RootTaskId,
    DateTime CreatedAt,
    bool IsAssignedToMe = false)
{
    // Стадия ПСИ: даты-пожелание (не блокируют слоты), признак круга-допоказа, ссылка на запись.
    // Init-свойства, чтобы не править позиционные конструкторы во всех проекциях TaskDto.
    public DateOnly? PsiStartDate { get; init; }
    public DateOnly? PsiEndDate { get; init; }
    public bool IsPsiRound { get; init; }
    public string? PsiRecordLink { get; init; }
}
