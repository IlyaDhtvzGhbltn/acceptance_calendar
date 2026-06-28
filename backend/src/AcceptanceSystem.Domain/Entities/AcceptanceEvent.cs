using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Domain.Entities;

// Неизменяемое событие по цели (Task/SubTask/Stage/Contract), append-only журнал: статус
// Task/SubTask проецируется из статус-меняющего подмножества (EventReducer), не выставляется
// напрямую; Activity-события и переходы Stage/Contract — только факт для ленты. Привязка
// полиморфная (как Attachment): TargetType + один из id. «Резолюция» в UI = Kind=Verdict.
public class AcceptanceEvent : BaseEntity
{
    public EventTarget TargetType { get; private set; }
    public Guid? TaskId { get; private set; }
    public Guid? SubTaskId { get; private set; }
    public Guid? StageId { get; private set; }
    public Guid? ContractId { get; private set; }
    public EventOutcome Outcome { get; private set; }
    public EventKind Kind { get; private set; }
    // Критичность замечания — только для вердикта CommentRaised (несёт severity в проекцию подзадачи).
    public SubTaskSeverity? Severity { get; private set; }
    public string? Comment { get; private set; }
    // Актор и Sequence проставляет инфраструктура при сливе (актор — из ICurrentUserService,
    // Sequence генерирует БД). Sequence — детерминированный порядок свёртки/треда: CreatedAt
    // совпадает у событий одного SaveChanges, его недостаточно.
    public Guid? ActorId { get; private set; }
    public string? ActorRole { get; private set; }
    public long Sequence { get; private set; }

    public User? Actor { get; private set; }

    private AcceptanceEvent() { }

    public static AcceptanceEvent CreateForTask(Guid taskId, EventOutcome outcome, string? comment = null)
    {
        if (taskId == Guid.Empty)
            throw new DomainException("Task is required for an event.");

        return new AcceptanceEvent
        {
            Id = Guid.NewGuid(),
            TargetType = EventTarget.Task,
            TaskId = taskId,
            Outcome = outcome,
            Kind = KindOf(outcome),
            Comment = Trim(comment)
        };
    }

    public static AcceptanceEvent CreateForSubTask(
        Guid subTaskId, EventOutcome outcome,
        SubTaskSeverity? severity = null, string? comment = null)
    {
        if (subTaskId == Guid.Empty)
            throw new DomainException("SubTask is required for an event.");

        return new AcceptanceEvent
        {
            Id = Guid.NewGuid(),
            TargetType = EventTarget.SubTask,
            SubTaskId = subTaskId,
            Outcome = outcome,
            Kind = KindOf(outcome),
            Severity = severity,
            Comment = Trim(comment)
        };
    }

    public static AcceptanceEvent CreateForStage(Guid stageId, EventOutcome outcome, string? comment = null)
    {
        if (stageId == Guid.Empty)
            throw new DomainException("Stage is required for an event.");

        return new AcceptanceEvent
        {
            Id = Guid.NewGuid(),
            TargetType = EventTarget.Stage,
            StageId = stageId,
            Outcome = outcome,
            Kind = KindOf(outcome),
            Comment = Trim(comment)
        };
    }

    public static AcceptanceEvent CreateForContract(Guid contractId, EventOutcome outcome, string? comment = null)
    {
        if (contractId == Guid.Empty)
            throw new DomainException("Contract is required for an event.");

        return new AcceptanceEvent
        {
            Id = Guid.NewGuid(),
            TargetType = EventTarget.Contract,
            ContractId = contractId,
            Outcome = outcome,
            Kind = KindOf(outcome),
            Comment = Trim(comment)
        };
    }

    // Обогащение при сливе в БД (инфраструктура): актор события.
    public void SetActor(Guid actorId, string actorRole)
    {
        ActorId = actorId;
        ActorRole = string.IsNullOrWhiteSpace(actorRole) ? null : actorRole;
    }

    // Глобальный монотонный порядок, проставляется инфраструктурой при сливе.
    public void SetSequence(long sequence) => Sequence = sequence;

    private static string? Trim(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    private static EventKind KindOf(EventOutcome outcome) => outcome switch
    {
        EventOutcome.TaskCommentsReviewStarted
            or EventOutcome.TaskCompleted
            or EventOutcome.TaskSentToRework
            or EventOutcome.TaskPsiPlanningStarted
            or EventOutcome.PsiCompleted => EventKind.Systemic,

        EventOutcome.PsiReworkCreated
            or EventOutcome.SubTasksFinalized
            or EventOutcome.TaskActivated
            or EventOutcome.TaskCancelled
            or EventOutcome.PsiDatesProposed
            or EventOutcome.PsiDatesConfirmed
            or EventOutcome.StageCompleted
            or EventOutcome.ContractClosed => EventKind.Lifecycle,

        EventOutcome.TaskDatesUpdated
            or EventOutcome.SubTaskCreated
            or EventOutcome.SubTaskReassigned
            or EventOutcome.SubTaskDeleted => EventKind.Activity,

        _ => EventKind.Verdict
    };
}
