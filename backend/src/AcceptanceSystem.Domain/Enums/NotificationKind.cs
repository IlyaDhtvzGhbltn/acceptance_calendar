namespace AcceptanceSystem.Domain.Enums;

public enum NotificationKind
{
    TaskCreated = 1,
    TaskValidated = 2,
    TaskRejected = 3,
    TaskCreatedForRP = 4,
    TaskActivated = 5,
    SubTaskCreated = 6,
    SubTaskHasComments = 7,
    TaskCompleted = 8,
    StageClosed = 9,
    ContractClosed = 10,
    TaskDateMoved = 11,
    ReminderT3 = 12,
    ReminderT1 = 13,
    TaskCancelled = 14,
    TaskResubmitted = 15,
    TaskApproved = 16,
    // Замечание исполнителя снято МП как нелегитимное — уведомляем автора замечания.
    SubTaskCommentDismissed = 17,
    // Приёмка-с-замечаниями: этап принят, у РП есть мелкие замечания на устранение.
    MinorCommentToFix = 18,
    // Мелкое замечание устранено и подтверждено исполнителем — уведомляем РП.
    MinorCommentResolved = 19,
    // Подзадача просрочена (Deadline < today && Pending) — уведомляем МП и администратора.
    SubTaskOverdue = 20,
    // Документация принята, нужна стадия ПСИ — уведомляем РП предложить даты ПСИ.
    PsiPlanningRequested = 21,
    // РП предложил даты ПСИ — уведомляем МП согласовать.
    PsiDatesProposed = 22,
    // Даты ПСИ согласованы — уведомляем валидатора провести ПСИ.
    PsiScheduledNotice = 23,
    // РП ответил на мелкое замечание — уведомляем автора (исполнителя) подтвердить устранение.
    MinorCommentAnswered = 24,
    // Исполнитель подтвердил устранение мелкого замечания — уведомляем МП/Админа принять решение.
    MinorRemediationPendingDecision = 25,
    // МП/Админ отклонил устранение мелкого замечания — уведомляем РП доработать (новый круг).
    MinorRemediationRejected = 26,
    // МП/Админ принял устранение мелкого замечания — уведомляем РП, что замечание закрыто.
    MinorRemediationAccepted = 27
}
