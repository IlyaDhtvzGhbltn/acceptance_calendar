namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskCompleteness;

// Комплектность документов задачи по матрице справочника для типа ГК задачи.
public sealed record TaskCompletenessDto(
    string ContractKind,
    int RequiredCount,
    int ProvidedCount,
    bool IsComplete,
    IReadOnlyList<CompletenessItemDto> Items);

public sealed record CompletenessItemDto(
    Guid DocumentTypeId,
    string Name,
    int OrderNumber,
    bool IsProvided);
