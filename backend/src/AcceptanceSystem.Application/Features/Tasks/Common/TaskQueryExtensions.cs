using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Common;

internal static class TaskQueryExtensions
{
    internal static async Task<TaskDto> ProjectTaskDtoAsync(
        this IApplicationDbContext context, Guid taskId, CancellationToken ct,
        bool isAssignedToMe = false) =>
        await context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Id == taskId)
            .Select(t => new TaskDto(
                t.Id, t.StageId, t.Stage.ContractId,
                t.Stage.Contract.Number, t.Stage.Contract.SystemName, t.Stage.Name,
                t.PlannedStartDate, t.PlannedEndDate,
                t.DesiredStartDate, t.DesiredEndDate, t.ActualEndDate,
                t.IsFinalDate, t.Status.ToString(), t.RejectionComment,
                t.CreatedById, t.CreatedBy.FullName,
                t.ValidatedBy != null ? t.ValidatedBy.FullName : null,
                t.ValidatedAt,
                t.ParentTaskId, t.RootTaskId, t.CreatedAt,
                isAssignedToMe)
            {
                PsiStartDate = t.PsiStartDate,
                PsiEndDate = t.PsiEndDate,
                IsPsiRound = t.IsPsiRound,
                PsiRecordLink = t.PsiRecordLink
            })
            .FirstAsync(ct);

    // Скрывает родителей, вытеснённых кругом: родитель застрял в терминальном HasComments, в реестрах
    // его представляет активный хвост цепочки (иначе висел бы рядом «мёртвой» карточкой). Промежуток
    // «HasComments, круг ещё не создан» виден — РП идёт создавать круг; Cancelled-круг освобождает слот.
    // Коррелированный NOT EXISTS, не навигация ChildTask: one-to-one ненадёжна — при отменённых кругах у
    // родителя несколько потомков (уникальный индекс отфильтрован по status<>Cancelled). Soft-deleted
    // потомки в подзапрос не попадают — глобальный фильтр DeletedAt==null, явный не нужен.
    internal static IQueryable<AcceptanceTask> ExcludeSupersededByRework(
        this IQueryable<AcceptanceTask> query, IQueryable<AcceptanceTask> allTasks) =>
        query.Where(t => !allTasks.Any(
            child => child.ParentTaskId == t.Id && child.Status != TaskStatus.Cancelled));

    // Видимость задач по роли в реестрах (доска/список/поиск): РП — задачи своих контрактов; исполнитель
    // (SRE/Аналитик/РМ) — где на него назначена подзадача; МП/Админ — без ограничений. Исполнительская
    // ветка требует отдельного запроса назначений (список TaskId) → метод async, а не чистый Expression.
    internal static async Task<IQueryable<AcceptanceTask>> WhereVisibleToAsync(
        this IQueryable<AcceptanceTask> query,
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        CancellationToken ct)
    {
        if (currentUser.Role == RoleNames.RP)
            return query.Where(t => t.Stage.Contract.OwnerId == currentUser.UserId);

        if (currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var assignedTaskIds = await context.SubTasks
                .Where(st => st.AssigneeId == currentUser.UserId)
                .Select(st => st.TaskId)
                .Distinct()
                .ToListAsync(ct);

            return query.Where(t => assignedTaskIds.Contains(t.Id));
        }

        return query;
    }

    // Единый расчёт «среднего числа кругов» для дашборда и отчёта: длина цепочки минус исходная задача
    // (цепочка из 1 → 0). Популяцию корней задаёт вызывающий через rootScope (дашборд — все, отчёт — за
    // период по PlannedStartDate); Cancelled из длины не исключаем — единая семантика (стандалон даёт 0).
    internal static async Task<double> AverageReworkRoundsAsync(
        this IQueryable<AcceptanceTask> rootScope,
        IQueryable<AcceptanceTask> allTasks,
        CancellationToken ct)
    {
        var rootIds = await rootScope
            .Where(t => t.ParentTaskId == null)
            .Select(t => t.Id)
            .ToListAsync(ct);

        if (rootIds.Count == 0)
            return 0;

        var chainCounts = await allTasks
            .Where(t => rootIds.Contains(t.RootTaskId))
            .GroupBy(t => t.RootTaskId)
            .Select(g => g.Count())
            .ToListAsync(ct);

        return chainCounts.Count > 0 ? chainCounts.Average(c => c - 1) : 0;
    }
}
