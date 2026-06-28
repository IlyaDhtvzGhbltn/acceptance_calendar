namespace AcceptanceSystem.Domain.Enums;

public enum TaskStatus
{
    PendingValidation = 1,
    ValidationRejected = 2,
    Validated = 3,
    Active = 4,
    Completed = 5,
    HasComments = 6,
    Cancelled = 7,
    Approved = 8,
    // Значение 9 (ReworkInProgress) удалено в V3.15: круг доработки подаётся сразу в PendingValidation.
    // Все подзадачи решены, есть замечания — МП проверяет их легитимность до развилки итога.
    CommentsReview = 10,
    // Стадия ПСИ (Модернизация/адаптация): документация принята, ход за РП — предложить даты ПСИ.
    PsiPendingPlanning = 11,
    // Даты ПСИ предложены РП, ход за МП — согласовать.
    PsiDatesPendingValidation = 12,
    // Даты ПСИ согласованы, активна подзадача ПСИ у валидатора задачи.
    PsiScheduled = 13
}
