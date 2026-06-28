using AcceptanceSystem.Application.Features.SubTasks.Common;

namespace AcceptanceSystem.Application.Features.Tasks.Common;

public sealed record TaskDetailDto(
    Guid Id,
    Guid StageId,
    Guid ContractId,
    string ContractNumber,
    string SystemName,
    string ContractKind,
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
    Guid ContractOwnerId,
    Guid? ChildTaskId,
    IReadOnlyList<SubTaskDto>? SubTasks,
    IReadOnlyList<TaskCommentDto>? Comments)
{
    // Стадия ПСИ: даты-пожелание, признак круга-допоказа, ссылка на запись.
    // ValidatedById — кому назначена ПСИ-подзадача (фронт показывает «Решение по ПСИ» валидатору).
    public DateOnly? PsiStartDate { get; init; }
    public DateOnly? PsiEndDate { get; init; }
    public bool IsPsiRound { get; init; }
    public string? PsiRecordLink { get; init; }
    public Guid? ValidatedById { get; init; }

    // Активная цепочка доработок (пусто для одиночной задачи). Фронт рисует виджет и понимает, где хвост.
    public IReadOnlyList<TaskChainItemDto> Chain { get; init; } = [];
}
