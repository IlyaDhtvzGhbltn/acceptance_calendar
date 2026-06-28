namespace AcceptanceSystem.Application.Features.Tasks.Common;

// Узел линейной цепочки доработок (активные задачи одного RootTaskId, по CreatedAt).
// ReworkNumber/ReworkLabel — нумерация «Исходная приёмка / Доработка N» (TaskChainResolver),
// IsCurrent отмечает открытую задачу. Кнопка «Отправить на доработку» — только на хвосте (ChildTaskId == null).
public sealed record TaskChainItemDto(
    Guid TaskId,
    int ReworkNumber,
    string ReworkLabel,
    string Status,
    DateOnly? PlannedStartDate,
    DateOnly? PlannedEndDate,
    DateTime CreatedAt,
    bool IsCurrent);
