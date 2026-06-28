namespace AcceptanceSystem.Domain.Enums;

// Типизированный исход резолюции — единый словарь «чем кончился» вердикт/переход.
// Статус задачи/подзадачи вычисляется как проекция потока этих исходов (EventReducer).
public enum EventOutcome
{
    // ── Вердикты и переходы задачи (цель — AcceptanceTask) ──
    TaskSubmitted = 1,              // РП подал на согласование (создание / доработка / переотправка)
    TaskRejected = 2,              // МП отклонил круг согласования
    TaskApproved = 3,             // МП согласовал даты
    SubTasksFinalized = 4,        // МП завершил назначение подзадач
    TaskActivated = 5,            // наступила плановая дата (системно)
    TaskCommentsReviewStarted = 6, // все подзадачи решены, есть замечания → проверка легитимности
    TaskCompleted = 7,            // благоприятный итог (этап принят)
    TaskSentToRework = 8,         // подтверждено критичное замечание → круг доработки
    TaskPsiPlanningStarted = 9,   // документация принята на ГК с ПСИ → стадия ПСИ
    PsiReworkCreated = 10,        // создан круг-допоказ ПСИ (после критичного замечания ПСИ)
    PsiDatesProposed = 11,        // РП предложил даты ПСИ
    PsiDatesConfirmed = 12,       // МП согласовал даты ПСИ
    PsiCompleted = 13,            // ПСИ завершено благоприятно
    TaskCancelled = 14,           // задача отменена

    // ── Вердикты подзадачи (цель — SubTask) ──
    SubTaskApproved = 50,
    CommentRaised = 51,
    CommentDismissed = 52,
    MinorAnswered = 53,
    MinorConfirmedResolved = 54,
    MinorRemediationAccepted = 55,
    MinorRemediationRejected = 56,
    // ПСИ-различение — только на входном решении ПСИ-подзадачи (роль MP): согласование и замечание.
    // Цикл устранения мелкого и снятие у ПСИ общие с обычными подзадачами (отдельных Psi-исходов нет).
    PsiSubTaskApproved = 57,
    PsiCommentRaised = 58,

    // ── Не-статусные события (Kind=Activity): структурные действия, в проекцию статуса не входят ──
    TaskDatesUpdated = 70,        // правка плановых дат задачи (без смены статуса)
    SubTaskCreated = 71,          // создана подзадача (ручной добор или авто при назначении)
    SubTaskReassigned = 72,       // сменён исполнитель подзадачи
    SubTaskDeleted = 73,          // подзадача удалена

    // ── Переходы Stage/Contract (Kind=Lifecycle): фиксируют закрытие, статус — прямое поле цели ──
    StageCompleted = 80,          // этап закрыт (все роли согласованы)
    ContractClosed = 81           // ГК закрыт (все этапы завершены, нет открытых мелких)
}
