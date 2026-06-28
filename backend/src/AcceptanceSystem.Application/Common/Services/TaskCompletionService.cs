using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Common.Services;

internal sealed class TaskCompletionService(
    IApplicationDbContext context,
    INotificationTriggerService notifications) : ITaskCompletionService
{
    public async Task TryAutoCompleteTaskAsync(AcceptanceTask task, CancellationToken ct)
    {
        var allSubTasks = task.SubTasks;

        if (allSubTasks.Any(st => st.Status == SubTaskStatus.Pending))
            return;

        if (!allSubTasks.Any())
            return;

        var anyHasComments = allSubTasks.Any(st => st.Status == SubTaskStatus.HasComments);

        if (anyHasComments)
        {
            // Замечания не уходят в круг автоматически — задача ждёт проверки легитимности МП.
            task.BeginCommentsReview();

            await notifications.NotifyCommentsReviewAsync(task, ct);
        }
        else
        {
            // Нет замечаний → благоприятный итог: закрыть/принять либо войти в стадию ПСИ.
            await FinalizeFavorableOutcomeAsync(task, hadMinorComments: false, ct);
        }
    }

    public async Task ResolveCommentsReviewAsync(AcceptanceTask task, CancellationToken ct)
    {
        var remainingComments = task.SubTasks
            .Where(st => st.Status == SubTaskStatus.HasComments)
            .ToList();

        if (remainingComments.Any(st => st.Severity == SubTaskSeverity.Critical))
        {
            // ≥1 подтверждённое критичное → круг доработки (в круг едут только критические;
            // мелкие остаются на родителе как приёмка-с-замечаниями и гейтят закрытие ГК).
            task.SetHasComments();

            return;
        }

        // Все замечания сняты, либо остались только мелкие → благоприятный итог:
        // этап принят (приёмка-с-замечаниями) либо вход в стадию ПСИ для ГК с ПСИ.
        await FinalizeFavorableOutcomeAsync(task, hadMinorComments: remainingComments.Any(), ct);
    }

    // Благоприятный итог: все 3 роли по линии (RootTaskId) согласованы + ГК с ПСИ + не круг-допоказ →
    // стадия ПСИ (этап не закрывается). Иначе Complete + каскад закрытия этапа. Гейт IsAllRolesAccepted
    // нужен, чтобы «благоприятный» круг одной роли не загнал в ПСИ до полной приёмки этапа.
    private async Task FinalizeFavorableOutcomeAsync(
        AcceptanceTask task, bool hadMinorComments, CancellationToken ct)
    {
        var chainTasks = await FetchChainAsync(task.RootTaskId, ct);

        if (IsAllRolesAccepted(chainTasks)
            && task.Stage.Contract.Kind.RequiresPsi()
            && !task.IsPsiRound)
        {
            task.BeginPsiPlanning();

            await notifications.NotifyPsiPlanningRequestedAsync(task, ct);

            // Мелкие замечания едут в стадию ПСИ и гейтят закрытие ГК как обычно.
            if (hadMinorComments)
                await notifications.NotifyMinorCommentsToFixAsync(task, ct);

            // Этап НЕ закрываем — он закроется после успешного решения по ПСИ.
            return;
        }

        task.Complete();

        await notifications.NotifyTaskCompletedAsync(task, ct);

        // Остались мелкие → этап принят, но РП их устраняет; закрытие ГК гейтится на уровне ГК
        // (TryAutoCloseContractAsync). Замечания сохранены прежними запросами → DB-гейт их видит, пробуем как обычно.
        if (hadMinorComments)
            await notifications.NotifyMinorCommentsToFixAsync(task, ct);

        await TryAutoCloseStageAsync(task, chainTasks, attemptContractClose: true, ct);
    }

    // Решение по ПСИ благоприятно (нет замечаний или только мелкое) → этап принят.
    public async Task CompletePsiAsync(AcceptanceTask task, bool isMinor, CancellationToken ct)
    {
        task.CompletePsi();

        await notifications.NotifyTaskCompletedAsync(task, ct);

        // Мелкое ПСИ-замечание остаётся на устранение и гейтит закрытие ГК (как B7). Оно добавлено
        // в этом же запросе и не сохранено → DB-гейт его не увидит, поэтому закрытие ГК пропускаем явно
        // (до-закроется при приёмке устранения). Этап всё равно закрыт.
        if (isMinor)
            await notifications.NotifyMinorCommentsToFixAsync(task, ct);

        var chainTasks = await FetchChainAsync(task.RootTaskId, ct);
        await TryAutoCloseStageAsync(task, chainTasks, attemptContractClose: !isMinor, ct);
    }

    private async Task<List<AcceptanceTask>> FetchChainAsync(Guid rootTaskId, CancellationToken ct) =>
        await context.AcceptanceTasks
            .Include(t => t.SubTasks)
            .Where(t => t.RootTaskId == rootTaskId
                        && t.Status != TaskStatus.Cancelled)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(ct);

    private async Task TryAutoCloseStageAsync(
        AcceptanceTask completedTask, List<AcceptanceTask> chainTasks,
        bool attemptContractClose, CancellationToken ct)
    {
        if (!IsAllRolesAccepted(chainTasks))
            return;

        var stage = completedTask.Stage;
        stage.MarkCompleted();

        await notifications.NotifyStageClosedAsync(stage, ct);

        if (attemptContractClose)
            await TryAutoCloseContractAsync(stage, ct);
    }

    private async Task TryAutoCloseContractAsync(Stage closedStage, CancellationToken ct)
    {
        // Текущий этап помечен завершённым в памяти (не сохранён) — исключаем его, проверяем остальные.
        var allOtherStagesCompleted = await context.Stages
            .Where(s => s.ContractId == closedStage.ContractId && s.Id != closedStage.Id)
            .AllAsync(s => s.IsCompleted, ct);

        if (!allOtherStagesCompleted)
            return;

        await FinalizeContractClosureAsync(closedStage.Contract, Guid.Empty, ct);
    }

    // Re-trigger закрытия ГК после приёмки устранения мелкого МП/Админом: этапы уже закрыты
    // (приёмка-с-замечаниями закрыла сразу), остаётся гейт мелких. resolvedSubTaskId исключаем из гейта
    // (его Accepted не сохранён) — хендлер фиксирует приёмку и закрытие ГК одним SaveChanges.
    public async Task TryCloseContractAfterRemediationAsync(
        Guid contractId, Guid resolvedSubTaskId, CancellationToken ct)
    {
        var contract = await context.Contracts
            .FirstOrDefaultAsync(c => c.Id == contractId, ct);

        if (contract is null)
            return;

        var allStagesCompleted = await context.Stages
            .Where(s => s.ContractId == contractId)
            .AllAsync(s => s.IsCompleted, ct);

        if (!allStagesCompleted)
            return;

        await FinalizeContractClosureAsync(contract, resolvedSubTaskId, ct);
    }

    // Закрытие ГК: гейт «нет открытых мелких» + Close + notify. Идемпотентно (пропуск, если уже закрыт).
    private async Task FinalizeContractClosureAsync(
        Contract contract, Guid excludeSubTaskId, CancellationToken ct)
    {
        if (contract.Status == ContractStatus.Closed)
            return;

        if (await HasUnresolvedMinorCommentsAsync(contract.Id, excludeSubTaskId, ct))
            return;

        contract.Close();

        await notifications.NotifyContractClosedAsync(contract, ct);
    }

    // ГК держат открытым SubTask с Severity=Minor и RemediationState != Accepted (устранение закрыто
    // только финальной приёмкой МП/Админа). Исключаем подзадачу, унесённую в круг (на неё ссылается
    // ParentSubTaskId потомка-копии) — там замечание рассматривается заново. Гранулярность на уровне
    // ПОДЗАДАЧИ, не задачи: в круг едут только критические (CreateReworkSubTasksAsync), мелкое той же
    // задачи остаётся на родителе и обязано гейтить — task-level исключение сняло бы его ошибочно.
    // Отменённый круг не замещает: его потомки не входят в contractTaskIds. excludeSubTaskId —
    // принимаемое замечание, чьё Accepted не сохранено (re-trigger); Guid.Empty в авто-каскаде = без исключения.
    private async Task<bool> HasUnresolvedMinorCommentsAsync(
        Guid contractId, Guid excludeSubTaskId, CancellationToken ct)
    {
        var stageIds = await context.Stages
            .Where(s => s.ContractId == contractId)
            .Select(s => s.Id)
            .ToListAsync(ct);

        // Отменённые задачи (как и в каскаде этапа) не учитываем — их замечания недействительны.
        var contractTaskIds = await context.AcceptanceTasks
            .Where(t => stageIds.Contains(t.StageId) && t.Status != TaskStatus.Cancelled)
            .Select(t => t.Id)
            .ToListAsync(ct);

        // Подзадачи, унесённые в круг (на них ссылается ParentSubTaskId потомка в неотменённой
        // задаче ГК) — замечание пересматривается в круге, на родителе уже не гейтит.
        var supersededSubTaskIds = await context.SubTasks
            .Where(st => st.ParentSubTaskId != null
                         && contractTaskIds.Contains(st.TaskId))
            .Select(st => st.ParentSubTaskId!.Value)
            .ToListAsync(ct);

        return await context.SubTasks.AnyAsync(st =>
            st.Id != excludeSubTaskId
            && contractTaskIds.Contains(st.TaskId)
            && !supersededSubTaskIds.Contains(st.Id)
            && st.Status == SubTaskStatus.HasComments
            && st.Severity == SubTaskSeverity.Minor
            && st.RemediationState != RemediationState.Accepted, ct);
    }

    private static bool IsAllRolesAccepted(List<AcceptanceTask> chainTasks)
    {
        var requiredRoles = new[] { SubTaskRole.SRE, SubTaskRole.Analyst, SubTaskRole.ReleaseManager };

        var allSubTasks = chainTasks
            .SelectMany(t => t.SubTasks)
            .Where(st => st.Status != SubTaskStatus.Pending)
            .OrderByDescending(st => st.DecidedAt)
            .ToList();

        foreach (var role in requiredRoles)
        {
            var latestForRole = allSubTasks.FirstOrDefault(st => st.Role == role);
            // Роль согласована (Approved) либо принята-с-замечаниями (мелкое не блокирует
            // этап — контроль смещён на закрытие ГК). Критичное сюда не доходит (идёт в круг).
            if (latestForRole is null
                || !(latestForRole.Status == SubTaskStatus.Approved
                     || (latestForRole.Status == SubTaskStatus.HasComments
                         && latestForRole.Severity == SubTaskSeverity.Minor)))
                return false;
        }

        return true;
    }
}
