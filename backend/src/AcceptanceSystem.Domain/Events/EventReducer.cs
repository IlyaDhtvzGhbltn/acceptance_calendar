using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Domain.Events;

// Проекция статуса задачи из потока резолюций. Чистая детерминированная свёртка:
// статус — функция последовательности исходов, а не самостоятельно выставляемое поле.
public static class EventReducer
{
    // Шаг проекции: статус после применения нового исхода к текущему. current==null — генезис.
    public static TaskStatus NextTask(TaskStatus? current, EventOutcome outcome)
    {
        // Подача на согласование открывает круг — из генезиса либо после отклонения.
        if (outcome == EventOutcome.TaskSubmitted
            && current is null or TaskStatus.ValidationRejected)
            return TaskStatus.PendingValidation;

        // Генезис круга-допоказа ПСИ (рождается сразу в планировании дат).
        if (outcome == EventOutcome.PsiReworkCreated && current is null)
            return TaskStatus.PsiPendingPlanning;

        // Отмена допустима из любого нетерминального статуса.
        if (outcome == EventOutcome.TaskCancelled
            && current is not null && !IsTerminal(current.Value))
            return TaskStatus.Cancelled;

        return (current, outcome) switch
        {
            (TaskStatus.PendingValidation, EventOutcome.TaskRejected) => TaskStatus.ValidationRejected,
            (TaskStatus.PendingValidation, EventOutcome.TaskApproved) => TaskStatus.Approved,
            (TaskStatus.Approved, EventOutcome.SubTasksFinalized) => TaskStatus.Validated,
            (TaskStatus.Validated, EventOutcome.TaskActivated) => TaskStatus.Active,
            (TaskStatus.Active, EventOutcome.TaskCommentsReviewStarted) => TaskStatus.CommentsReview,
            (TaskStatus.Active, EventOutcome.TaskCompleted) => TaskStatus.Completed,
            (TaskStatus.Active, EventOutcome.TaskSentToRework) => TaskStatus.HasComments,
            (TaskStatus.Active, EventOutcome.TaskPsiPlanningStarted) => TaskStatus.PsiPendingPlanning,
            (TaskStatus.CommentsReview, EventOutcome.TaskCompleted) => TaskStatus.Completed,
            (TaskStatus.CommentsReview, EventOutcome.TaskSentToRework) => TaskStatus.HasComments,
            (TaskStatus.CommentsReview, EventOutcome.TaskPsiPlanningStarted) => TaskStatus.PsiPendingPlanning,
            (TaskStatus.PsiPendingPlanning, EventOutcome.PsiDatesProposed) => TaskStatus.PsiDatesPendingValidation,
            (TaskStatus.PsiDatesPendingValidation, EventOutcome.PsiDatesProposed) => TaskStatus.PsiDatesPendingValidation,
            (TaskStatus.PsiDatesPendingValidation, EventOutcome.PsiDatesConfirmed) => TaskStatus.PsiScheduled,
            (TaskStatus.PsiScheduled, EventOutcome.PsiCompleted) => TaskStatus.Completed,
            (TaskStatus.PsiScheduled, EventOutcome.TaskSentToRework) => TaskStatus.HasComments,
            _ => throw new DomainException(
                $"AcceptanceEvent outcome {outcome} is not valid from task status {current?.ToString() ?? "none"}.")
        };
    }

    // Полная свёртка потока — для тест-сторожа (Project(поток)==Status) и будущего чтения.
    // Порядок по Sequence: CreatedAt совпадает у событий одного SaveChanges, недетерминирован.
    // Activity-события (правка дат и т.п.) не статус-меняющие — исключаются.
    public static TaskStatus ProjectTask(IEnumerable<AcceptanceEvent> events)
    {
        TaskStatus? status = null;
        foreach (var e in events.Where(e => e.Kind != EventKind.Activity).OrderBy(e => e.Sequence))
            status = NextTask(status, e.Outcome);

        return status ?? throw new DomainException("AcceptanceEvent stream is empty.");
    }

    // Шаг проекции подзадачи: (Status, Severity, RemediationState) после вердикта. current==null —
    // генезис (Pending). severity из payload только для замечания. Валидирует допустимость перехода
    // (симметрично NextTask) — вердикт не в том состоянии не должен дать тихо неверную проекцию.
    // RemediationState (цикл устранения мелкого) — тоже проекция, выводится из потока исходов.
    public static (SubTaskStatus Status, SubTaskSeverity? Severity, RemediationState? Remediation) NextSubTask(
        (SubTaskStatus Status, SubTaskSeverity? Severity, RemediationState? Remediation)? current,
        EventOutcome outcome,
        SubTaskSeverity? severity = null)
    {
        var (status, sev, rem) = current ?? (SubTaskStatus.Pending, null, null);

        return (status, outcome) switch
        {
            (SubTaskStatus.Pending, EventOutcome.SubTaskApproved or EventOutcome.PsiSubTaskApproved)
                => (SubTaskStatus.Approved, null, null),
            // Мелкое замечание открывает цикл устранения (Open); критичное — без него.
            (SubTaskStatus.Pending, EventOutcome.CommentRaised or EventOutcome.PsiCommentRaised)
                => (SubTaskStatus.HasComments, severity,
                    severity == SubTaskSeverity.Minor ? RemediationState.Open : null),
            // Вето МП: статус → Approved; критичность и состояние устранения исходного сохраняются.
            (SubTaskStatus.HasComments, EventOutcome.CommentDismissed)
                => (SubTaskStatus.Approved, sev, rem),
            // Цикл устранения мелкого замечания: РП ответил → исполнитель подтвердил → МП принял/отклонил.
            (SubTaskStatus.HasComments, EventOutcome.MinorAnswered)
                when rem is RemediationState.Open or RemediationState.AnsweredByRp
                => (SubTaskStatus.HasComments, sev, RemediationState.AnsweredByRp),
            (SubTaskStatus.HasComments, EventOutcome.MinorConfirmedResolved)
                when rem == RemediationState.AnsweredByRp
                => (SubTaskStatus.HasComments, sev, RemediationState.Resolved),
            (SubTaskStatus.HasComments, EventOutcome.MinorRemediationAccepted)
                when rem == RemediationState.Resolved
                => (SubTaskStatus.HasComments, sev, RemediationState.Accepted),
            (SubTaskStatus.HasComments, EventOutcome.MinorRemediationRejected)
                when rem == RemediationState.Resolved
                => (SubTaskStatus.HasComments, sev, RemediationState.Open),
            _ => throw new DomainException(
                $"AcceptanceEvent outcome {outcome} is not valid from subtask status {status} / remediation {rem?.ToString() ?? "none"}.")
        };
    }

    // Полная свёртка потока подзадачи — сторож инварианта «проекция == (Status, Severity, Remediation)».
    // Порядок по Sequence; severity для замечания берётся из самого вердикта (AcceptanceEvent.Severity).
    // Activity-события (создание/переназначение/удаление) не статус-меняющие — исключаются.
    public static (SubTaskStatus Status, SubTaskSeverity? Severity, RemediationState? Remediation) ProjectSubTask(
        IEnumerable<AcceptanceEvent> events)
    {
        (SubTaskStatus Status, SubTaskSeverity? Severity, RemediationState? Remediation)? state = null;
        foreach (var e in events.Where(e => e.Kind != EventKind.Activity).OrderBy(e => e.Sequence))
            state = NextSubTask(state, e.Outcome, e.Severity);

        return state ?? throw new DomainException("AcceptanceEvent stream is empty.");
    }

    private static bool IsTerminal(TaskStatus status) =>
        status is TaskStatus.Completed or TaskStatus.HasComments or TaskStatus.Cancelled;
}
