using AcceptanceSystem.Domain.Entities;

namespace AcceptanceSystem.Application.Common.Interfaces;

public interface INotificationTriggerService
{
    Task NotifyTaskCreatedAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTaskCreatedForRpAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTaskApprovedAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTaskApprovedNeedsSubTasksAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTaskRejectedAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTaskResubmittedAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTaskActivatedAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyTasksActivatedBatchAsync(IReadOnlyList<AcceptanceTask> tasks, CancellationToken ct);
    Task NotifyTaskDateMovedAsync(AcceptanceTask task, DateOnly oldStartDate, DateOnly oldEndDate, Guid changedByUserId, CancellationToken ct);
    Task NotifyTaskCancelledAsync(AcceptanceTask task, Guid cancelledByUserId, CancellationToken ct);
    Task NotifySubTasksCreatedBatchAsync(IReadOnlyList<SubTask> subTasks, CancellationToken ct);
    // Все подзадачи решены, есть замечания — МП проверяет их легитимность.
    Task NotifyCommentsReviewAsync(AcceptanceTask task, CancellationToken ct);
    // Замечание снято МП как нелегитимное — уведомляем исполнителя (автора замечания).
    Task NotifySubTaskCommentDismissedAsync(SubTask subTask, CancellationToken ct);
    // Приёмка-с-замечаниями: этап принят, у РП есть мелкие замечания на устранение.
    Task NotifyMinorCommentsToFixAsync(AcceptanceTask task, CancellationToken ct);
    // РП ответил на мелкое замечание — уведомляем автора (исполнителя) подтвердить устранение.
    Task NotifyMinorCommentAnsweredAsync(SubTask subTask, CancellationToken ct);
    // Исполнитель подтвердил устранение — уведомляем МП и админов вынести решение (принять/отклонить).
    Task NotifyMinorRemediationPendingDecisionAsync(SubTask subTask, CancellationToken ct);
    // МП/Админ отклонил устранение — уведомляем РП-владельца доработать (subTask.Task должен быть загружен).
    Task NotifyMinorRemediationRejectedAsync(SubTask subTask, string reason, CancellationToken ct);
    // МП/Админ принял устранение — уведомляем РП-владельца (subTask.Task должен быть загружен).
    Task NotifyMinorRemediationAcceptedAsync(SubTask subTask, CancellationToken ct);
    Task NotifyTaskCompletedAsync(AcceptanceTask task, CancellationToken ct);
    Task NotifyStageClosedAsync(Stage stage, CancellationToken ct);
    Task NotifyContractClosedAsync(Contract contract, CancellationToken ct);
    Task NotifyReminderT3Async(AcceptanceTask task, CancellationToken ct);
    Task NotifyReminderT1Async(AcceptanceTask task, CancellationToken ct);
    // Просроченные подзадачи — уведомляем МП и администратора (исполнителю не шлём).
    // Батч: получатели глобальны и одинаковы для всех подзадач, резолвятся один раз.
    Task NotifySubTasksOverdueBatchAsync(IReadOnlyList<SubTask> subTasks, CancellationToken ct);
    // Документация принята на ГК с ПСИ — уведомляем РП предложить даты ПСИ.
    Task NotifyPsiPlanningRequestedAsync(AcceptanceTask task, CancellationToken ct);
    // РП предложил даты ПСИ — уведомляем МП согласовать.
    Task NotifyPsiDatesProposedAsync(AcceptanceTask task, CancellationToken ct);
    // Даты ПСИ согласованы — уведомляем валидатора (исполнителя ПСИ-подзадачи) провести ПСИ.
    Task NotifyPsiScheduledAsync(AcceptanceTask task, CancellationToken ct);
}
