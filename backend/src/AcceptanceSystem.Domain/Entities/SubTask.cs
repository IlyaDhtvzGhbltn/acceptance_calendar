using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Domain.Events;

namespace AcceptanceSystem.Domain.Entities;

public class SubTask : BaseEntity, IEventSource
{
    public Guid TaskId { get; private set; }
    public SubTaskRole Role { get; private set; }
    public Guid AssigneeId { get; private set; }
    public string Title { get; private set; } = null!;
    // Период планового выполнения (опц.): StartDate — начало, Deadline — конец/крайний срок.
    // Просрочка и отчёты — по Deadline. Обе даты вместе либо обе пусты.
    public DateOnly? StartDate { get; private set; }
    public DateOnly? Deadline { get; private set; }
    public SubTaskStatus Status { get; private set; }
    public string? Comment { get; private set; }
    // Критичность замечания (только когда Status == HasComments); задаёт исполнитель.
    public SubTaskSeverity? Severity { get; private set; }
    // Обоснование МП при снятии замечания как нелегитимного (вето); только для снятых.
    public string? DismissalReason { get; private set; }
    // Устранение мелкого замечания (приёмка-с-замечаниями); валидно только при
    // Status == HasComments && Severity == Minor. Ответ РП — свободный текст.
    public RemediationState? RemediationState { get; private set; }
    public string? RemediationResponse { get; private set; }
    // Момент подтверждения устранения мелкого замечания; база для метрики «время до устранения».
    public DateTime? RemediationResolvedAt { get; private set; }
    // Решение МП/Админа по устранению (приёмка/отклонение). Отдельно от DecidedById/At, которые
    // держат «последний вердикт по роли» для IsAllRolesAccepted и метрики отчёта — их не трогаем.
    public Guid? RemediationDecidedById { get; private set; }
    public DateTime? RemediationDecidedAt { get; private set; }
    public Guid? DecidedById { get; private set; }
    public DateTime? DecidedAt { get; private set; }

    public Guid? ParentSubTaskId { get; private set; }

    public AcceptanceTask Task { get; private set; } = null!;
    public User Assignee { get; private set; } = null!;
    public User? DecidedBy { get; private set; }
    public User? RemediationDecidedBy { get; private set; }
    public SubTask? ParentSubTask { get; private set; }

    // Резолюции, накопленные доменными переходами в текущей сессии (см. AcceptanceTask).
    private readonly List<AcceptanceEvent> _newEvents = new();

    private SubTask() { }

    public static SubTask Create(Guid taskId, SubTaskRole role, Guid assigneeId, string title)
    {
        if (taskId == Guid.Empty)
            throw new DomainException("Task is required.");

        if (assigneeId == Guid.Empty)
            throw new DomainException("Assignee is required.");

        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("SubTask title is required.");

        var subTask = new SubTask
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            Role = role,
            AssigneeId = assigneeId,
            Title = title.Trim(),
            Status = SubTaskStatus.Pending
        };
        subTask.RecordEvent(EventOutcome.SubTaskCreated);
        return subTask;
    }

    public static SubTask CreateRework(
        Guid taskId, SubTaskRole role, Guid assigneeId, string title, Guid parentSubTaskId)
    {
        if (parentSubTaskId == Guid.Empty)
            throw new DomainException("Parent subtask is required for rework.");

        var subTask = Create(taskId, role, assigneeId, title);
        subTask.ParentSubTaskId = parentSubTaskId;
        return subTask;
    }

    public void Approve(Guid userId)
    {
        if (Status != SubTaskStatus.Pending)
            throw new DomainException($"Cannot approve subtask in status {Status}.");

        if (userId == Guid.Empty)
            throw new DomainException("Decider is required.");

        DecidedById = userId;
        DecidedAt = DateTime.UtcNow;
        // ПСИ-подзадача (роль MP) несёт отдельный исход — поток семантически точен
        // (проекция статуса одинакова, см. EventReducer.NextSubTask).
        RecordStatusEvent(Role == SubTaskRole.MP
            ? EventOutcome.PsiSubTaskApproved
            : EventOutcome.SubTaskApproved);
    }

    public void Reassign(Guid newAssigneeId)
    {
        if (Status != SubTaskStatus.Pending)
            throw new DomainException($"Cannot reassign subtask in status {Status}.");

        if (newAssigneeId == Guid.Empty)
            throw new DomainException("Assignee is required.");

        AssigneeId = newAssigneeId;
        RecordEvent(EventOutcome.SubTaskReassigned);
    }

    // Удаление подзадачи (черновик раздачи): событие фиксируем до Remove —
    // запись остаётся в ленте (поток живёт с soft-deleted целью как история).
    public void MarkDeleted() => RecordEvent(EventOutcome.SubTaskDeleted);

    // Период подзадачи; задаёт МП на шаге назначения (и при ручном доборе). Обе null — не отслеживать.
    // Начало без конца бессмысленно; конец без начала допустим (просто крайний срок, как до V3.11).
    public void SetSchedule(DateOnly? startDate, DateOnly? endDate)
    {
        if (Status != SubTaskStatus.Pending)
            throw new DomainException($"Cannot set schedule on subtask in status {Status}.");

        if (startDate is { } s)
        {
            if (endDate is not { } e)
                throw new DomainException("Subtask start date requires an end date.");
            if (s > e)
                throw new DomainException("Subtask start date must not be after the end date.");
        }

        StartDate = startDate;
        Deadline = endDate;
    }

    public void AddComment(Guid userId, string comment, SubTaskSeverity severity)
    {
        if (Status != SubTaskStatus.Pending)
            throw new DomainException($"Cannot add comment to subtask in status {Status}.");

        if (userId == Guid.Empty)
            throw new DomainException("Decider is required.");

        if (string.IsNullOrWhiteSpace(comment))
            throw new DomainException("Comment is required.");

        Comment = comment.Trim();
        DecidedById = userId;
        DecidedAt = DateTime.UtcNow;
        // Status, Severity и RemediationState (Open для мелкого) — проекция вердикта.
        // ПСИ-подзадача (роль MP) несёт отдельный исход (проекция та же, см. NextSubTask).
        RecordStatusEvent(
            Role == SubTaskRole.MP ? EventOutcome.PsiCommentRaised : EventOutcome.CommentRaised,
            severity, comment);
    }

    // Вето МП: нелегитимное замечание снимается — подзадача согласована, исходный комментарий
    // сохраняется, причина снятия фиксируется.
    public void DismissComment(Guid userId, string reason)
    {
        if (Status != SubTaskStatus.HasComments)
            throw new DomainException($"Cannot dismiss comment on subtask in status {Status}.");

        if (userId == Guid.Empty)
            throw new DomainException("Decider is required.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Dismissal reason is required.");

        DismissalReason = reason.Trim();
        // Снятие — решение МП: датируем его, чтобы «последнее по роли» в IsAllRolesAccepted
        // (сортировка по DecidedAt) отражало момент снятия, а не исходного замечания.
        DecidedById = userId;
        DecidedAt = DateTime.UtcNow;
        // Причина снятия идёт в само событие — поток самодостаточен (история строится из него).
        RecordStatusEvent(EventOutcome.CommentDismissed, comment: DismissalReason);
    }

    // Приёмка-с-замечаниями: РП отвечает на мелкое замечание (текст). Повторный ответ
    // до подтверждения допустим; после Resolved замечание закрыто — отвечать нельзя.
    public void AnswerMinorComment(string response)
    {
        if (Status != SubTaskStatus.HasComments || Severity != SubTaskSeverity.Minor
            || RemediationState is not (Enums.RemediationState.Open or Enums.RemediationState.AnsweredByRp))
            throw new DomainException("Cannot answer: not an open minor remark.");

        if (string.IsNullOrWhiteSpace(response))
            throw new DomainException("Response is required.");

        RemediationResponse = response.Trim();
        // Текст ответа РП идёт в само событие — поток самодостаточен.
        RecordStatusEvent(EventOutcome.MinorAnswered, comment: RemediationResponse);
    }

    // Исполнитель-автор подтверждает устранение мелкого замечания после ответа РП.
    // Устранение ещё не финал — ждёт приёмки МП/Админа (AcceptMinorRemediation).
    public void ConfirmMinorResolved()
    {
        if (Status != SubTaskStatus.HasComments || Severity != SubTaskSeverity.Minor
            || RemediationState != Enums.RemediationState.AnsweredByRp)
            throw new DomainException("Cannot confirm: minor remark has not been answered.");

        RemediationResolvedAt = DateTime.UtcNow;
        RecordStatusEvent(EventOutcome.MinorConfirmedResolved);
    }

    // Финальная приёмка устранения менеджером/админом — замечание закрыто (закрывает ГК).
    public void AcceptMinorRemediation(Guid deciderId)
    {
        if (Status != SubTaskStatus.HasComments || Severity != SubTaskSeverity.Minor
            || RemediationState != Enums.RemediationState.Resolved)
            throw new DomainException("Cannot accept: minor remark is not awaiting a manager decision.");

        if (deciderId == Guid.Empty)
            throw new DomainException("Decider is required.");

        RemediationDecidedById = deciderId;
        RemediationDecidedAt = DateTime.UtcNow;
        RecordStatusEvent(EventOutcome.MinorRemediationAccepted);
    }

    // Отклонение устранения менеджером/админом — замечание возвращается РП на новый круг (Open).
    // reason идёт в само событие (поток самодостаточен); обработчик дополнительно цепляет файлы.
    public AcceptanceEvent RejectMinorRemediation(Guid deciderId, string? reason = null)
    {
        if (Status != SubTaskStatus.HasComments || Severity != SubTaskSeverity.Minor
            || RemediationState != Enums.RemediationState.Resolved)
            throw new DomainException("Cannot reject: minor remark is not awaiting a manager decision.");

        if (deciderId == Guid.Empty)
            throw new DomainException("Decider is required.");

        RemediationResolvedAt = null;
        RemediationDecidedById = deciderId;
        RemediationDecidedAt = DateTime.UtcNow;
        return RecordStatusEvent(EventOutcome.MinorRemediationRejected, comment: reason);
    }

    // Единственная точка смены (Status, Severity): вердикт фиксируется событием, поля — его
    // проекция (EventReducer.NextSubTask). Метаданные (DecidedBy/At, Comment, DismissalReason,
    // RemediationState) ставит вызывающий метод.
    private AcceptanceEvent RecordStatusEvent(
        EventOutcome outcome, SubTaskSeverity? severity = null, string? comment = null)
    {
        (Status, Severity, RemediationState) =
            EventReducer.NextSubTask((Status, Severity, RemediationState), outcome, severity);
        var @event = AcceptanceEvent.CreateForSubTask(Id, outcome, severity, comment);
        _newEvents.Add(@event);
        return @event;
    }

    // Не-статусное событие (Activity): фиксируется в потоке, Status НЕ трогает и reducer не дёргает.
    private void RecordEvent(EventOutcome outcome, string? comment = null) =>
        _newEvents.Add(AcceptanceEvent.CreateForSubTask(Id, outcome, comment: comment));

    public IReadOnlyList<AcceptanceEvent> DrainNewEvents()
    {
        var drained = new List<AcceptanceEvent>(_newEvents);
        _newEvents.Clear();
        return drained;
    }
}
