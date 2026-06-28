using AcceptanceSystem.Domain.Entities;

namespace AcceptanceSystem.Application.Common.Interfaces;

public interface ITaskCompletionService
{
    Task TryAutoCompleteTaskAsync(AcceptanceTask task, CancellationToken ct);

    // Развилка после проверки легитимности замечаний МП (статус CommentsReview):
    // ≥1 подтверждённое критичное → круг; иначе (все сняты / только мелкие) → этап принят.
    Task ResolveCommentsReviewAsync(AcceptanceTask task, CancellationToken ct);

    // Повторная попытка закрыть ГК после устранения мелкого замечания: все этапы
    // завершены и не осталось открытых мелких → ГК закрывается. resolvedSubTaskId
    // исключается из гейта (его Resolved фиксируется одним SaveChanges с закрытием ГК).
    Task TryCloseContractAfterRemediationAsync(Guid contractId, Guid resolvedSubTaskId, CancellationToken ct);

    // Решение по ПСИ благоприятно (нет замечаний или только мелкое) → этап принят.
    // isMinor → мелкое ПСИ-замечание остаётся на устранение (гейтит закрытие ГК, как B7).
    Task CompletePsiAsync(AcceptanceTask task, bool isMinor, CancellationToken ct);
}
