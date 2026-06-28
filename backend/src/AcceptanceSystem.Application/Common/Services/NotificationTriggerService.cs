using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Common.Services;

internal sealed class NotificationTriggerService(IApplicationDbContext context) : INotificationTriggerService
{
    private readonly IApplicationDbContext _context = context;

    private sealed record Recipient(Guid Id, string Email);

    // Дедуп-набор получателей: один пользователь — одно уведомление, первый источник побеждает (TryAdd).
    // Сворачивает повторявшуюся 9× ручную сборку Dictionary<Guid,string> по нескольким источникам.
    private sealed class RecipientSet
    {
        private readonly Dictionary<Guid, string> _byId = new();

        public RecipientSet Add(Recipient recipient)
        {
            _byId.TryAdd(recipient.Id, recipient.Email);
            return this;
        }

        public RecipientSet Add(IEnumerable<Recipient> recipients)
        {
            foreach (var r in recipients) _byId.TryAdd(r.Id, r.Email);
            return this;
        }

        public RecipientSet Remove(Guid userId)
        {
            _byId.Remove(userId);
            return this;
        }

        public IEnumerable<(Guid Id, string Email)> Entries => _byId.Select(e => (e.Key, e.Value));
    }

    private const string DateFormat = "dd.MM.yyyy";

    // Период дат для текста уведомления; null-дата → пустая часть (как было в интерполяции).
    private static string Period(DateOnly? from, DateOnly? to) =>
        $"{from?.ToString(DateFormat)} – {to?.ToString(DateFormat)}";

    private void AddNotification(
        Guid userId, string email, NotificationKind kind, string payload,
        Guid? taskId = null, Guid? subTaskId = null)
    {
        var notification = Notification.Create(userId, kind, payload, taskId, subTaskId);
        _context.Notifications.Add(notification);
        _context.EmailOutboxEntries.Add(EmailOutbox.Create(
            notification.Id, email, BuildEmailSubject(kind), BuildEmailBody(payload)));
    }

    private static string BuildEmailSubject(NotificationKind kind) => kind switch
    {
        NotificationKind.TaskCreated => "Новая задача на приёмку",
        NotificationKind.TaskValidated => "Задача подтверждена",
        NotificationKind.TaskRejected => "Задача отклонена",
        NotificationKind.TaskResubmitted => "Задача повторно отправлена",
        NotificationKind.TaskActivated => "Задача активирована",
        NotificationKind.SubTaskCreated => "Назначена подзадача",
        NotificationKind.SubTaskHasComments => "Замечания: требуется проверка легитимности",
        NotificationKind.SubTaskCommentDismissed => "Замечание снято менеджером приёмки",
        NotificationKind.MinorCommentToFix => "Этап принят с замечаниями — устраните мелкие",
        NotificationKind.MinorCommentResolved => "Мелкое замечание устранено",
        NotificationKind.MinorCommentAnswered => "РП ответил на мелкое замечание — подтвердите устранение",
        NotificationKind.MinorRemediationPendingDecision => "Устранение мелкого замечания — примите или отклоните",
        NotificationKind.MinorRemediationRejected => "Устранение мелкого замечания отклонено",
        NotificationKind.MinorRemediationAccepted => "Устранение мелкого замечания принято",
        NotificationKind.TaskCompleted => "Задача завершена",
        NotificationKind.StageClosed => "Этап закрыт",
        NotificationKind.ContractClosed => "Контракт закрыт",
        NotificationKind.TaskDateMoved => "Даты задачи изменены",
        NotificationKind.TaskCancelled => "Задача отменена",
        NotificationKind.ReminderT3 => "Напоминание: 3 дня до начала задачи",
        NotificationKind.ReminderT1 => "Напоминание: 1 день до начала задачи",
        NotificationKind.SubTaskOverdue => "Подзадача просрочена",
        NotificationKind.TaskCreatedForRP => "Создана задача",
        NotificationKind.TaskApproved => "Задача утверждена — завершите раздачу подзадач",
        NotificationKind.PsiPlanningRequested => "Требуется ПСИ — предложите даты",
        NotificationKind.PsiDatesProposed => "Предложены даты ПСИ — согласуйте",
        NotificationKind.PsiScheduledNotice => "ПСИ назначено — проведите испытания",
        _ => "Уведомление системы приёмки"
    };

    private static string BuildEmailBody(string payload) =>
        $"<html><body><p>{System.Net.WebUtility.HtmlEncode(payload)}</p></body></html>";

    public async Task NotifyTaskCreatedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Создана задача на этап приёмки (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var recipients = await GetActiveMpRecipientsAsync(ct);

        foreach (var r in recipients)
            AddNotification(r.Id, r.Email, NotificationKind.TaskCreated, payload);
    }

    public async Task NotifyTaskCreatedForRpAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Для вас создана задача на этап приёмки (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var owner = await GetContractOwnerAsync(task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.TaskCreatedForRP, payload);
    }

    public async Task NotifyTaskApprovedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача согласована (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var owner = await GetContractOwnerAsync(task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.TaskValidated, payload);
    }

    public async Task NotifyTaskApprovedNeedsSubTasksAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача утверждена, завершите раздачу подзадач (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var recipients = await GetActiveMpRecipientsAsync(ct);

        foreach (var r in recipients)
            AddNotification(r.Id, r.Email, NotificationKind.TaskApproved, payload);
    }

    public async Task NotifyTaskRejectedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача отклонена (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var owner = await GetContractOwnerAsync(task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.TaskRejected, payload);
    }

    public async Task NotifyTaskResubmittedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача повторно отправлена на согласование (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var recipients = await GetActiveMpRecipientsAsync(ct);

        foreach (var r in recipients)
            AddNotification(r.Id, r.Email, NotificationKind.TaskResubmitted, payload);
    }

    public async Task NotifyTaskActivatedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача активирована (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var mps = await GetActiveMpRecipientsAsync(ct);
        var assignees = await GetSubTaskAssigneesAsync(task.Id, ct);

        var recipients = new RecipientSet().Add(mps).Add(assignees);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.TaskActivated, payload);
    }

    public async Task NotifyTasksActivatedBatchAsync(IReadOnlyList<AcceptanceTask> tasks, CancellationToken ct)
    {
        if (tasks.Count == 0) return;

        var mps = await GetActiveMpRecipientsAsync(ct);

        var taskIds = tasks.Select(t => t.Id).ToList();
        var assigneesByTask = (await _context.SubTasks
                .AsNoTracking()
                .Where(st => taskIds.Contains(st.TaskId))
                .Select(st => new { st.TaskId, st.AssigneeId, st.Assignee.Email })
                .Distinct()
                .ToListAsync(ct))
            .GroupBy(x => x.TaskId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => new Recipient(x.AssigneeId, x.Email)).ToList());

        foreach (var task in tasks)
        {
            var payload = $"Задача активирована (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

            var recipients = new RecipientSet().Add(mps);

            if (assigneesByTask.TryGetValue(task.Id, out var assignees))
                recipients.Add(assignees);

            foreach (var (id, email) in recipients.Entries)
                AddNotification(id, email, NotificationKind.TaskActivated, payload);
        }
    }

    public async Task NotifyTaskDateMovedAsync(
        AcceptanceTask task, DateOnly oldStartDate, DateOnly oldEndDate, Guid changedByUserId, CancellationToken ct)
    {
        var payload = $"Даты задачи изменены: {Period(oldStartDate, oldEndDate)} → {Period(task.PlannedStartDate, task.PlannedEndDate)}";

        var changedByRole = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == changedByUserId)
            .Select(u => u.Role)
            .FirstAsync(ct);

        var recipients = new RecipientSet();

        if (changedByRole == UserRole.MP)
        {
            var admins = await _context.Users.AsNoTracking()
                .Where(u => u.Role == UserRole.Admin && u.IsActive)
                .Select(u => new Recipient(u.Id, u.Email)).ToListAsync(ct);
            recipients.Add(admins);
        }
        else
        {
            var mps = await GetActiveMpRecipientsAsync(ct);
            recipients.Add(mps);
        }

        var owner = await GetContractOwnerAsync(task.StageId, ct);
        recipients.Add(owner);

        var assignees = await GetSubTaskAssigneesAsync(task.Id, ct);
        recipients.Add(assignees);

        recipients.Remove(changedByUserId);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.TaskDateMoved, payload);
    }

    public async Task NotifyTaskCancelledAsync(AcceptanceTask task, Guid cancelledByUserId, CancellationToken ct)
    {
        var payload = $"Задача отменена (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var cancelledByRole = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == cancelledByUserId)
            .Select(u => u.Role)
            .FirstAsync(ct);

        if (cancelledByRole == UserRole.RP)
        {
            var mps = await GetActiveMpRecipientsAsync(ct);

            foreach (var r in mps.Where(r => r.Id != cancelledByUserId))
                AddNotification(r.Id, r.Email, NotificationKind.TaskCancelled, payload);
        }
        else
        {
            var owner = await GetContractOwnerAsync(task.StageId, ct);

            if (owner.Id != cancelledByUserId)
                AddNotification(owner.Id, owner.Email, NotificationKind.TaskCancelled, payload);
        }
    }

    public async Task NotifySubTasksCreatedBatchAsync(IReadOnlyList<SubTask> subTasks, CancellationToken ct)
    {
        if (subTasks.Count == 0) return;

        var assigneeIds = subTasks.Select(st => st.AssigneeId).Distinct().ToList();
        var emailMap = await _context.Users.AsNoTracking()
            .Where(u => assigneeIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email, ct);

        foreach (var subTask in subTasks)
        {
            var payload = $"Вам назначена подзадача «{subTask.Title}» (роль: {subTask.Role})";
            if (emailMap.TryGetValue(subTask.AssigneeId, out var email))
                AddNotification(subTask.AssigneeId, email, NotificationKind.SubTaskCreated, payload);
        }
    }

    public async Task NotifyCommentsReviewAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача требует проверки легитимности замечаний (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var recipients = await GetActiveMpRecipientsAsync(ct);

        foreach (var r in recipients)
            AddNotification(r.Id, r.Email, NotificationKind.SubTaskHasComments, payload);
    }

    public async Task NotifySubTaskCommentDismissedAsync(SubTask subTask, CancellationToken ct)
    {
        var assignee = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == subTask.AssigneeId)
            .Select(u => new Recipient(u.Id, u.Email))
            .FirstAsync(ct);

        var payload = $"Ваше замечание по подзадаче «{subTask.Title}» снято менеджером приёмки: {subTask.DismissalReason}";

        AddNotification(assignee.Id, assignee.Email, NotificationKind.SubTaskCommentDismissed, payload);
    }

    public async Task NotifyMinorCommentsToFixAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Этап принят с замечаниями — устраните мелкие замечания (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var owner = await GetContractOwnerAsync(task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.MinorCommentToFix, payload);
    }

    public async Task NotifyMinorCommentAnsweredAsync(SubTask subTask, CancellationToken ct)
    {
        // Best-effort пуш: если автор недоступен (деактивирован/удалён) — пропускаем.
        // Уведомление вторично; оно не должно откатить уже выполненный ответ РП.
        var assignee = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == subTask.AssigneeId)
            .Select(u => new Recipient(u.Id, u.Email))
            .FirstOrDefaultAsync(ct);

        if (assignee is null)
            return;

        var payload = $"РП ответил на ваше мелкое замечание по подзадаче «{subTask.Title}»: {subTask.RemediationResponse} — подтвердите устранение";

        AddNotification(assignee.Id, assignee.Email, NotificationKind.MinorCommentAnswered, payload);
    }

    public async Task NotifyMinorRemediationPendingDecisionAsync(SubTask subTask, CancellationToken ct)
    {
        var payload = $"Исполнитель подтвердил устранение мелкого замечания по подзадаче «{subTask.Title}» — примите или отклоните";

        // Решение выносит МП/Админ — глобальные получатели, резолвим оба набора с дедупом.
        var recipients = new RecipientSet()
            .Add(await GetActiveMpRecipientsAsync(ct))
            .Add(await GetActiveAdminRecipientsAsync(ct));

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.MinorRemediationPendingDecision, payload);
    }

    public async Task NotifyMinorRemediationRejectedAsync(SubTask subTask, string reason, CancellationToken ct)
    {
        var payload = $"Менеджер отклонил устранение мелкого замечания по подзадаче «{subTask.Title}»: {reason} — доработайте";

        var owner = await GetContractOwnerAsync(subTask.Task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.MinorRemediationRejected, payload);
    }

    public async Task NotifyMinorRemediationAcceptedAsync(SubTask subTask, CancellationToken ct)
    {
        var payload = $"Менеджер принял устранение мелкого замечания по подзадаче «{subTask.Title}» — замечание закрыто";

        var owner = await GetContractOwnerAsync(subTask.Task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.MinorRemediationAccepted, payload);
    }

    public async Task NotifyTaskCompletedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Задача завершена (даты: {Period(task.PlannedStartDate, task.PlannedEndDate)})";

        var owner = await GetContractOwnerAsync(task.StageId, ct);
        var mps = await GetActiveMpRecipientsAsync(ct);

        var recipients = new RecipientSet().Add(owner).Add(mps);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.TaskCompleted, payload);
    }

    public async Task NotifyStageClosedAsync(Stage stage, CancellationToken ct)
    {
        var payload = $"Этап «{stage.Name}» закрыт";

        var ownerData = await _context.Contracts
            .AsNoTracking()
            .Where(c => c.Id == stage.ContractId)
            .Select(c => new Recipient(c.OwnerId, c.Owner.Email))
            .FirstAsync(ct);

        var mps = await GetActiveMpRecipientsAsync(ct);

        var recipients = new RecipientSet().Add(ownerData).Add(mps);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.StageClosed, payload);
    }

    public async Task NotifyContractClosedAsync(Contract contract, CancellationToken ct)
    {
        var payload = $"Государственный контракт «{contract.Number}» ({contract.SystemName}) закрыт";

        var mps = await GetActiveMpRecipientsAsync(ct);
        var admins = await _context.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Admin && u.IsActive)
            .Select(u => new Recipient(u.Id, u.Email))
            .ToListAsync(ct);

        var owner = await _context.Contracts
            .AsNoTracking()
            .Where(c => c.Id == contract.Id)
            .Select(c => new Recipient(c.OwnerId, c.Owner.Email))
            .FirstAsync(ct);

        var recipients = new RecipientSet().Add(owner).Add(mps).Add(admins);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.ContractClosed, payload);
    }

    public async Task NotifyReminderT3Async(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Напоминание: 3 рабочих дня до начала задачи ({Period(task.PlannedStartDate, task.PlannedEndDate)})";
        var recipients = await GetReminderRecipientsAsync(task, ct);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.ReminderT3, payload, taskId: task.Id);
    }

    public async Task NotifyReminderT1Async(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Напоминание: 1 рабочий день до начала задачи ({Period(task.PlannedStartDate, task.PlannedEndDate)})";
        var recipients = await GetReminderRecipientsAsync(task, ct);

        foreach (var (id, email) in recipients.Entries)
            AddNotification(id, email, NotificationKind.ReminderT1, payload, taskId: task.Id);
    }

    public async Task NotifySubTasksOverdueBatchAsync(IReadOnlyList<SubTask> subTasks, CancellationToken ct)
    {
        if (subTasks.Count == 0) return;

        // Получатели глобальны (активные МП + Админы) и одинаковы для всех — резолвим один раз.
        var recipients = new RecipientSet()
            .Add(await GetActiveMpRecipientsAsync(ct))
            .Add(await GetActiveAdminRecipientsAsync(ct));

        foreach (var subTask in subTasks)
        {
            // Дедуп (однократно на подзадачу) — по колонке SubTaskId, см. NotifyOverdueSubTasksCommandHandler.
            var payload = $"Подзадача «{subTask.Title}» (роль: {subTask.Role}) просрочена. Срок: {subTask.Deadline?.ToString(DateFormat)}";
            foreach (var (id, email) in recipients.Entries)
                AddNotification(id, email, NotificationKind.SubTaskOverdue, payload, subTaskId: subTask.Id);
        }
    }

    public async Task NotifyPsiPlanningRequestedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = "Документация принята — предложите примерные даты ПСИ";

        var owner = await GetContractOwnerAsync(task.StageId, ct);

        AddNotification(owner.Id, owner.Email, NotificationKind.PsiPlanningRequested, payload);
    }

    public async Task NotifyPsiDatesProposedAsync(AcceptanceTask task, CancellationToken ct)
    {
        var payload = $"Предложены даты ПСИ ({Period(task.PsiStartDate, task.PsiEndDate)}) — согласуйте";

        var recipients = await GetActiveMpRecipientsAsync(ct);

        foreach (var r in recipients)
            AddNotification(r.Id, r.Email, NotificationKind.PsiDatesProposed, payload);
    }

    public async Task NotifyPsiScheduledAsync(AcceptanceTask task, CancellationToken ct)
    {
        if (task.ValidatedById is null)
            return;

        var payload = $"ПСИ назначено ({Period(task.PsiStartDate, task.PsiEndDate)}) — проведите испытания";

        var validator = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == task.ValidatedById.Value)
            .Select(u => new Recipient(u.Id, u.Email))
            .FirstAsync(ct);

        AddNotification(validator.Id, validator.Email, NotificationKind.PsiScheduledNotice, payload);
    }

    private async Task<RecipientSet> GetReminderRecipientsAsync(AcceptanceTask task, CancellationToken ct)
    {
        var owner = await GetContractOwnerAsync(task.StageId, ct);
        var mps = await GetActiveMpRecipientsAsync(ct);
        var assignees = await GetSubTaskAssigneesAsync(task.Id, ct);

        return new RecipientSet().Add(owner).Add(mps).Add(assignees);
    }

    private async Task<List<Recipient>> GetActiveMpRecipientsAsync(CancellationToken ct)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.MP && u.IsActive)
            .Select(u => new Recipient(u.Id, u.Email))
            .ToListAsync(ct);
    }

    private async Task<List<Recipient>> GetActiveAdminRecipientsAsync(CancellationToken ct)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Admin && u.IsActive)
            .Select(u => new Recipient(u.Id, u.Email))
            .ToListAsync(ct);
    }

    private async Task<Recipient> GetContractOwnerAsync(Guid stageId, CancellationToken ct)
    {
        return await _context.Stages
            .AsNoTracking()
            .Where(s => s.Id == stageId)
            .Select(s => new Recipient(s.Contract.OwnerId, s.Contract.Owner.Email))
            .FirstAsync(ct);
    }

    private async Task<List<Recipient>> GetSubTaskAssigneesAsync(Guid taskId, CancellationToken ct)
    {
        return await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.TaskId == taskId)
            .Select(st => new Recipient(st.AssigneeId, st.Assignee.Email))
            .Distinct()
            .ToListAsync(ct);
    }
}
