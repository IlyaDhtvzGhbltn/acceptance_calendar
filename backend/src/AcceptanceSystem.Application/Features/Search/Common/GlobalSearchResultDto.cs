using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;

namespace AcceptanceSystem.Application.Features.Search.Common;

// Результат глобального поиска шапки: переиспользуем готовые DTO контракта и задачи —
// фронт уже умеет их рисовать, новые типы не нужны.
public sealed record GlobalSearchResultDto(
    IReadOnlyList<ContractDto> Contracts,
    IReadOnlyList<TaskDto> Tasks);
