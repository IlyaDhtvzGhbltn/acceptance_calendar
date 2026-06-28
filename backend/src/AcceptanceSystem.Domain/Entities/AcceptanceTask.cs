using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Domain.Events;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Domain.Entities;

public class AcceptanceTask : BaseEntity, IEventSource
{
    public Guid StageId { get; private set; }
    public Guid? ParentTaskId { get; private set; }
    public Guid RootTaskId { get; private set; }
    // Даты назначаются МП/Админом при согласовании (Approve), поэтому до него null.
    public DateOnly? PlannedStartDate { get; private set; }
    public DateOnly? PlannedEndDate { get; private set; }
    // Окно-пожелание РП: ориентир для МП, слоты не блокирует. Меняется до Approve, им не затирается.
    public DateOnly? DesiredStartDate { get; private set; }
    public DateOnly? DesiredEndDate { get; private set; }
    public DateOnly? ActualEndDate { get; private set; }
    public bool IsFinalDate { get; private set; }
    public TaskStatus Status { get; private set; }
    public string? RejectionComment { get; private set; }
    public Guid CreatedById { get; private set; }
    public Guid? ValidatedById { get; private set; }
    public DateTime? ValidatedAt { get; private set; }
    // Примерные даты ПСИ: РП предлагает, МП согласует. Слоты не блокируют — «призрак» в календаре.
    public DateOnly? PsiStartDate { get; private set; }
    public DateOnly? PsiEndDate { get; private set; }
    // Признак круга-допоказа: содержит только ПСИ-подзадачу (без 3 ролей), не входит повторно в ПСИ.
    public bool IsPsiRound { get; private set; }
    // Ссылка на запись ПСИ (рабочая группа/протокол — вне системы); заполняет МП.
    public string? PsiRecordLink { get; private set; }

    public Stage Stage { get; private set; } = null!;
    public AcceptanceTask? ParentTask { get; private set; }
    public AcceptanceTask? ChildTask { get; private set; }
    public AcceptanceTask RootTask { get; private set; } = null!;
    public User CreatedBy { get; private set; } = null!;
    public User? ValidatedBy { get; private set; }
    public ICollection<SubTask> SubTasks { get; private set; } = new List<SubTask>();

    // Резолюции текущей сессии; инфраструктура сливает при SaveChanges. Не navigation-коллекция:
    // вставка self-ref RootTaskId в граф сохранённой задачи ломает сохранение (особенно InMemory).
    private readonly List<AcceptanceEvent> _newEvents = new();

    private AcceptanceTask() { }

    public static AcceptanceTask Create(
        Guid stageId, Guid createdById,
        DateOnly? plannedStartDate = null, DateOnly? plannedEndDate = null,
        DateOnly? desiredStartDate = null, DateOnly? desiredEndDate = null,
        string? submissionComment = null)
    {
        if (stageId == Guid.Empty)
            throw new DomainException("Stage is required.");

        if (createdById == Guid.Empty)
            throw new DomainException("Creator is required.");

        ValidateDateRange(plannedStartDate, plannedEndDate);
        ValidateDateRange(desiredStartDate, desiredEndDate);

        var task = new AcceptanceTask
        {
            Id = Guid.NewGuid(),
            StageId = stageId,
            PlannedStartDate = plannedStartDate,
            PlannedEndDate = plannedEndDate,
            DesiredStartDate = desiredStartDate,
            DesiredEndDate = desiredEndDate,
            IsFinalDate = false,
            CreatedById = createdById
        };
        task.RootTaskId = task.Id;
        task.RecordStatusEvent(EventOutcome.TaskSubmitted, submissionComment);
        return task;
    }

    public static AcceptanceTask CreateRework(
        Guid stageId, Guid createdById, Guid parentTaskId, Guid rootTaskId,
        DateOnly? plannedStartDate = null, DateOnly? plannedEndDate = null,
        DateOnly? desiredStartDate = null, DateOnly? desiredEndDate = null,
        string? submissionComment = null)
    {
        if (stageId == Guid.Empty)
            throw new DomainException("Stage is required.");

        if (createdById == Guid.Empty)
            throw new DomainException("Creator is required.");

        if (parentTaskId == Guid.Empty)
            throw new DomainException("Parent task is required for rework.");

        if (rootTaskId == Guid.Empty)
            throw new DomainException("Root task is required for rework.");

        ValidateDateRange(plannedStartDate, plannedEndDate);
        ValidateDateRange(desiredStartDate, desiredEndDate);

        var task = new AcceptanceTask
        {
            Id = Guid.NewGuid(),
            StageId = stageId,
            PlannedStartDate = plannedStartDate,
            PlannedEndDate = plannedEndDate,
            DesiredStartDate = desiredStartDate,
            DesiredEndDate = desiredEndDate,
            IsFinalDate = false,
            CreatedById = createdById,
            ParentTaskId = parentTaskId,
            RootTaskId = rootTaskId
        };
        // Круг доработки сразу подаётся на согласование МП (как первичная заявка); фазы подготовки
        // нет — РП прикладывает документы при создании.
        task.RecordStatusEvent(EventOutcome.TaskSubmitted, submissionComment);
        return task;
    }

    // Круг-допоказ ПСИ (после критичного замечания): без 3 ролей и без шага Approve —
    // рождается сразу в планировании дат ПСИ. ValidatedById копируется (исполнитель ПСИ-подзадачи).
    public static AcceptanceTask CreatePsiRework(
        Guid stageId, Guid createdById, Guid parentTaskId, Guid rootTaskId,
        Guid validatedById, DateTime? validatedAt)
    {
        if (stageId == Guid.Empty)
            throw new DomainException("Stage is required.");

        if (createdById == Guid.Empty)
            throw new DomainException("Creator is required.");

        if (parentTaskId == Guid.Empty)
            throw new DomainException("Parent task is required for rework.");

        if (rootTaskId == Guid.Empty)
            throw new DomainException("Root task is required for rework.");

        if (validatedById == Guid.Empty)
            throw new DomainException("Validator is required for a PSI round.");

        var task = new AcceptanceTask
        {
            Id = Guid.NewGuid(),
            StageId = stageId,
            IsFinalDate = false,
            IsPsiRound = true,
            CreatedById = createdById,
            ParentTaskId = parentTaskId,
            RootTaskId = rootTaskId,
            ValidatedById = validatedById,
            ValidatedAt = validatedAt
        };
        // Допоказ проходит тот же цикл дат: РП предлагает → МП согласует.
        task.RecordStatusEvent(EventOutcome.PsiReworkCreated);
        return task;
    }

    public AcceptanceEvent Reject(string comment)
    {
        if (Status != TaskStatus.PendingValidation)
            throw new DomainException($"Cannot reject task in status {Status}.");

        if (string.IsNullOrWhiteSpace(comment))
            throw new DomainException("Rejection comment is required.");

        RejectionComment = comment.Trim();
        return RecordStatusEvent(EventOutcome.TaskRejected, comment);
    }

    public AcceptanceEvent Resubmit(string? comment = null)
    {
        if (Status != TaskStatus.ValidationRejected)
            throw new DomainException($"Cannot resubmit task in status {Status}.");

        RejectionComment = null;
        return RecordStatusEvent(EventOutcome.TaskSubmitted, comment);
    }

    // Согласование: МП/Админ фиксирует даты (если не были заданы при создании) и утверждает задачу.
    public void Approve(Guid userId, DateOnly plannedStartDate, DateOnly plannedEndDate)
    {
        if (Status != TaskStatus.PendingValidation)
            throw new DomainException($"Cannot approve task in status {Status}.");

        if (userId == Guid.Empty)
            throw new DomainException("Validator is required.");

        ValidateDateRange(plannedStartDate, plannedEndDate);

        PlannedStartDate = plannedStartDate;
        PlannedEndDate = plannedEndDate;
        IsFinalDate = true;
        ValidatedById = userId;
        ValidatedAt = DateTime.UtcNow;
        RecordStatusEvent(EventOutcome.TaskApproved);
    }

    public void MarkValidated()
    {
        if (Status != TaskStatus.Approved)
            throw new DomainException($"Cannot mark as validated in status {Status}.");

        RecordStatusEvent(EventOutcome.SubTasksFinalized);
    }

    public void Activate()
    {
        if (Status != TaskStatus.Validated)
            throw new DomainException($"Cannot activate task in status {Status}.");

        RecordStatusEvent(EventOutcome.TaskActivated);
    }

    // Активная задача со всеми решёнными подзадачами и замечаниями: МП проверяет их легитимность
    // до развилки итога (вместо прежнего авто-HasComments).
    public void BeginCommentsReview()
    {
        if (Status != TaskStatus.Active)
            throw new DomainException($"Cannot begin comments review in status {Status}.");

        RecordStatusEvent(EventOutcome.TaskCommentsReviewStarted);
    }

    // Active — обычное завершение без замечаний; CommentsReview — итог проверки легитимности
    // (все замечания сняты, либо остались только мелкие → приёмка-с-замечаниями).
    public void Complete(DateOnly? actualEndDate = null)
    {
        if (Status is not (TaskStatus.Active or TaskStatus.CommentsReview))
            throw new DomainException($"Cannot complete task in status {Status}.");

        if (actualEndDate.HasValue &&
            (actualEndDate.Value < PlannedStartDate || actualEndDate.Value > PlannedEndDate))
            throw new DomainException("Actual end date must be between the start date and the planned end date.");

        ActualEndDate = actualEndDate;
        RecordStatusEvent(EventOutcome.TaskCompleted);
    }

    // Итог проверки легитимности при ≥1 подтверждённом критичном замечании → круг доработки.
    // PsiScheduled — критичное замечание ПСИ: задача замещается кругом-допоказом.
    // Active допускается для обратной совместимости (демо-seed/прямые сценарии).
    public void SetHasComments()
    {
        if (Status is not (TaskStatus.Active or TaskStatus.CommentsReview or TaskStatus.PsiScheduled))
            throw new DomainException($"Cannot set HasComments on task in status {Status}.");

        RecordStatusEvent(EventOutcome.TaskSentToRework);
    }

    // Документация принята (3 роли согласованы) на ГК с ПСИ — задача не закрывается,
    // а входит в стадию ПСИ: ход за РП (предложить даты).
    public void BeginPsiPlanning()
    {
        if (Status is not (TaskStatus.Active or TaskStatus.CommentsReview))
            throw new DomainException($"Cannot begin PSI planning in status {Status}.");

        RecordStatusEvent(EventOutcome.TaskPsiPlanningStarted);
    }

    // РП предлагает (или уточняет) примерные даты ПСИ. Слоты не блокирует.
    public void ProposePsiDates(DateOnly psiStartDate, DateOnly psiEndDate)
    {
        if (Status is not (TaskStatus.PsiPendingPlanning or TaskStatus.PsiDatesPendingValidation))
            throw new DomainException($"Cannot propose PSI dates in status {Status}.");

        ValidateDateRange(psiStartDate, psiEndDate);

        PsiStartDate = psiStartDate;
        PsiEndDate = psiEndDate;
        RecordStatusEvent(EventOutcome.PsiDatesProposed);
    }

    // Любой МП согласует предложенные даты ПСИ — далее создаётся ПСИ-подзадача у валидатора.
    public void ConfirmPsiDates()
    {
        if (Status != TaskStatus.PsiDatesPendingValidation)
            throw new DomainException($"Cannot confirm PSI dates in status {Status}.");

        RecordStatusEvent(EventOutcome.PsiDatesConfirmed);
    }

    // ПСИ завершено благоприятно (нет замечаний или только мелкие) — этап принимается.
    public void CompletePsi()
    {
        if (Status != TaskStatus.PsiScheduled)
            throw new DomainException($"Cannot complete PSI in status {Status}.");

        RecordStatusEvent(EventOutcome.PsiCompleted);
    }

    // Ссылка на запись ПСИ (точечная пометка условного слоя); МП фиксирует в ходе стадии ПСИ.
    public void SetPsiRecordLink(string? recordLink)
    {
        if (Status is not (TaskStatus.PsiScheduled or TaskStatus.Completed))
            throw new DomainException($"Cannot set PSI record link in status {Status}.");

        PsiRecordLink = string.IsNullOrWhiteSpace(recordLink) ? null : recordLink.Trim();
    }

    public void Cancel()
    {
        if (IsTerminal(Status))
            throw new DomainException($"Cannot cancel task in terminal status {Status}.");

        RecordStatusEvent(EventOutcome.TaskCancelled);
    }

    public void UpdateDates(DateOnly plannedStartDate, DateOnly plannedEndDate)
    {
        if (IsTerminal(Status))
            throw new DomainException($"Cannot update dates of task in terminal status {Status}.");

        ValidateDateRange(plannedStartDate, plannedEndDate);

        PlannedStartDate = plannedStartDate;
        PlannedEndDate = plannedEndDate;
        RecordEvent(EventOutcome.TaskDatesUpdated);
    }

    // Пожелание РП правится только до Approve (после — историческое). Обе null = очистить.
    public void UpdateDesiredWindow(DateOnly? desiredStartDate, DateOnly? desiredEndDate)
    {
        if (Status is not (TaskStatus.PendingValidation or TaskStatus.ValidationRejected))
            throw new DomainException($"Cannot update desired window in status {Status}.");

        ValidateDateRange(desiredStartDate, desiredEndDate);

        DesiredStartDate = desiredStartDate;
        DesiredEndDate = desiredEndDate;
    }

    // Единственная точка смены статуса: переход фиксируется событием, статус — его проекция
    // статус-меняющего подмножества потока; прямых присваиваний Status в домене нет.
    // current=null при генезисе (Status ещё не спроецирован).
    private AcceptanceEvent RecordStatusEvent(EventOutcome outcome, string? comment = null)
    {
        Status = EventReducer.NextTask(Status == default(TaskStatus) ? null : Status, outcome);
        var @event = AcceptanceEvent.CreateForTask(Id, outcome, comment);
        _newEvents.Add(@event);
        return @event;
    }

    // Не-статусное событие (Activity): фиксируется в потоке, но Status НЕ трогает и reducer не дёргает.
    private void RecordEvent(EventOutcome outcome, string? comment = null) =>
        _newEvents.Add(AcceptanceEvent.CreateForTask(Id, outcome, comment));

    // Инфраструктура (SaveChanges) извлекает накопленные события для персистенции и очищает буфер.
    public IReadOnlyList<AcceptanceEvent> DrainNewEvents()
    {
        var drained = new List<AcceptanceEvent>(_newEvents);
        _newEvents.Clear();
        return drained;
    }

    private static void ValidateDateRange(DateOnly? start, DateOnly? end)
    {
        // Даты заданы парой или обе пусты; конец не раньше начала.
        if (start.HasValue != end.HasValue)
            throw new DomainException("Both start and end dates must be provided together.");

        if (start.HasValue && end!.Value < start.Value)
            throw new DomainException("End date must be on or after start date.");
    }

    private static bool IsTerminal(TaskStatus status) =>
        status is TaskStatus.Completed or TaskStatus.HasComments or TaskStatus.Cancelled;
}
