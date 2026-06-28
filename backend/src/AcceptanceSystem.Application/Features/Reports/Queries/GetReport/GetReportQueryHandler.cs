using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Reports.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;
using SubTaskStatus = AcceptanceSystem.Domain.Enums.SubTaskStatus;
using SubTaskSeverity = AcceptanceSystem.Domain.Enums.SubTaskSeverity;
using RemediationState = AcceptanceSystem.Domain.Enums.RemediationState;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Reports.Queries.GetReport;

public sealed class GetReportQueryHandler
    : IRequestHandler<GetReportQuery, Result<ReportDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public GetReportQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<ReportDto>> Handle(GetReportQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<ReportDto>(Error.UserAccessDenied);

        var contractsByStatus = await _context.Contracts
            .AsNoTracking()
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var contractsByKind = await _context.Contracts
            .AsNoTracking()
            .GroupBy(c => c.Kind)
            .Select(g => new { Kind = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Kind, x => x.Count, cancellationToken);

        var tasksQuery = _context.AcceptanceTasks.AsNoTracking().AsQueryable();
        if (request.DateFrom.HasValue)
            tasksQuery = tasksQuery.Where(t => t.PlannedStartDate >= request.DateFrom.Value);
        if (request.DateTo.HasValue)
            tasksQuery = tasksQuery.Where(t => t.PlannedStartDate <= request.DateTo.Value);

        // Среднее число кругов доработки за период (общий расчёт с дашбордом).
        var avgReworkRounds = await tasksQuery
            .AverageReworkRoundsAsync(_context.AcceptanceTasks.AsNoTracking(), cancellationToken);

        var completedTasks = await tasksQuery
            .Where(t => t.Status == TaskStatus.Completed)
            .Select(t => new { t.CreatedAt, t.ActualEndDate, t.PlannedEndDate })
            .ToListAsync(cancellationToken);

        // Длительность — по фактической дате, иначе плановой. Задачи без обеих (Completed в обход
        // согласования) исключаем — длительность не определена. Виден только в отчёте за всё время:
        // фильтр периода по PlannedStartDate их отсекает.
        var taskDurationDays = completedTasks
            .Select(t => new { End = t.ActualEndDate ?? t.PlannedEndDate, t.CreatedAt })
            .Where(t => t.End.HasValue)
            .Select(t => t.End!.Value.ToDateTime(TimeOnly.MinValue).Subtract(t.CreatedAt).TotalDays)
            .ToList();

        double avgTaskDurationDays = taskDurationDays.Count > 0
            ? taskDurationDays.Average()
            : 0;

        var commentsByRole = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.Status == SubTaskStatus.HasComments)
            .GroupBy(st => st.Role)
            .Select(g => new { Role = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Role, x => x.Count, cancellationToken);

        var commentsByAssignee = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.Status == SubTaskStatus.HasComments)
            .GroupBy(st => st.Assignee.FullName)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Name, x => x.Count, cancellationToken);

        var today = _dateTimeProvider.Today;
        var overduePlannedDateCount = await _context.Stages
            .AsNoTracking()
            .CountAsync(s => s.PlannedDate.HasValue
                          && s.PlannedDate.Value < today
                          && !s.IsCompleted, cancellationToken);

        // Задачи по неделям (активные) — у согласованных задач даты заданы.
        var activeTasks = await tasksQuery
            .Where(t => t.Status == TaskStatus.Active || t.Status == TaskStatus.Completed
                || t.Status == TaskStatus.HasComments)
            .Where(t => t.PlannedStartDate != null)
            .Select(t => t.PlannedStartDate!.Value)
            .ToListAsync(cancellationToken);

        var tasksPerWeek = activeTasks
            .GroupBy(d =>
            {
                var dayOfWeek = (int)d.DayOfWeek;
                var monday = d.AddDays(-(dayOfWeek == 0 ? 6 : dayOfWeek - 1));
                return monday;
            })
            .OrderBy(g => g.Key)
            .Select(g => new WeeklyTaskCount(g.Key, g.Count()))
            .ToList();

        // ПСИ-метрики — за всё время (как снятые/мелкие/замечания ниже): фильтр периода бьёт
        // только потоковые метрики по PlannedStartDate, а у кругов-допоказов плановой даты нет —
        // под ним они выпали бы из счёта целиком.
        var psiStatuses = new[]
        {
            TaskStatus.PsiPendingPlanning,
            TaskStatus.PsiDatesPendingValidation,
            TaskStatus.PsiScheduled
        };

        var psiTasks = _context.AcceptanceTasks.AsNoTracking();

        // Вошедшие в стадию (по статусу или проставленным датам ПСИ), без допоказов и отменённых —
        // чтобы числитель ⊆ знаменателя и доля ≤ 100%.
        var psiTaskCount = await psiTasks
            .CountAsync(t => !t.IsPsiRound && t.Status != TaskStatus.Cancelled
                          && (psiStatuses.Contains(t.Status) || t.PsiStartDate != null), cancellationToken);

        var psiReshowCount = await psiTasks
            .CountAsync(t => t.IsPsiRound, cancellationToken);

        // Знаменатель доли — самостоятельные приёмки (без допоказов и отменённых).
        var acceptanceTaskCount = await psiTasks
            .CountAsync(t => !t.IsPsiRound && t.Status != TaskStatus.Cancelled, cancellationToken);

        var psiTaskSharePercent = acceptanceTaskCount > 0
            ? (double)psiTaskCount / acceptanceTaskCount * 100
            : 0;

        // Снятые МП как нелегитимные замечания (вето), по ролям.
        var dismissedCommentsByRole = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.DismissalReason != null)
            .GroupBy(st => st.Role)
            .Select(g => new { Role = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Role, x => x.Count, cancellationToken);

        // Мелкие замечания и время до устранения (Resolved − выставлено). Снятые МП нелегитимные
        // (DismissalReason) не мелкие — учтены в «снятых».
        var minorComments = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.Severity == SubTaskSeverity.Minor && st.DismissalReason == null)
            .Select(st => new { st.RemediationState, st.DecidedAt, st.RemediationResolvedAt })
            .ToListAsync(cancellationToken);

        var minorCommentCount = minorComments.Count;
        // «Устранено» = устранение принято МП/Админом (Accepted), а не только подтверждено исполнителем.
        var resolvedMinor = minorComments
            .Where(m => m.RemediationState == RemediationState.Accepted)
            .ToList();
        var resolvedMinorCommentCount = resolvedMinor.Count;

        // Среднее — только по замечаниям с известным моментом устранения: устранённые до ввода
        // RemediationResolvedAt (V3.7) идут в счётчик, но не во время.
        double avgMinorResolutionDays = 0;
        var timedEvents = resolvedMinor
            .Where(m => m.RemediationResolvedAt.HasValue && m.DecidedAt.HasValue)
            .ToList();
        if (timedEvents.Count > 0)
            avgMinorResolutionDays = timedEvents
                .Average(m => Math.Max(0, (m.RemediationResolvedAt!.Value - m.DecidedAt!.Value).TotalDays));

        // Соблюдение дедлайнов подзадач. «В срок» = вердикт (Approve/замечание) не позже дедлайна;
        // «нарушение» = вердикт позже срока ИЛИ ещё в работе с прошедшим сроком (та же просрочка,
        // что в детекте уведомлений: Pending на Active-задаче). Не наступившие сроки в знаменатель не входят.
        var deadlineSubTasks = await _context.SubTasks
            .AsNoTracking()
            .Where(st => st.Deadline != null)
            .Select(st => new { st.Deadline, st.Status, st.DecidedAt, ParentStatus = st.Task.Status })
            .ToListAsync(cancellationToken);

        // DecidedAt в UTC, Deadline/today — календарные даты бизнес-зоны (Москва); приводим момент
        // решения к бизнес-дате, иначе met/late и overdue оказались бы в разных зонах.
        var subTasksWithDeadline = deadlineSubTasks.Count;
        var subTasksMetDeadline = deadlineSubTasks.Count(st =>
            st.DecidedAt.HasValue && _dateTimeProvider.ToBusinessDate(st.DecidedAt.Value) <= st.Deadline!.Value);
        var subTasksDecidedLate = deadlineSubTasks.Count(st =>
            st.DecidedAt.HasValue && _dateTimeProvider.ToBusinessDate(st.DecidedAt.Value) > st.Deadline!.Value);
        var subTasksOverdue = deadlineSubTasks.Count(st =>
            st.Status == SubTaskStatus.Pending && st.ParentStatus == TaskStatus.Active
            && st.Deadline!.Value < today);

        // Знаменатель — определившиеся: решённые (в срок/с опозданием) + ещё просроченные.
        var deadlineEvaluated = subTasksMetDeadline + subTasksDecidedLate + subTasksOverdue;
        var deadlineCompliancePercent = deadlineEvaluated > 0
            ? (double)subTasksMetDeadline / deadlineEvaluated * 100
            : 0;

        return Result.Success(new ReportDto(
            contractsByStatus,
            contractsByKind,
            Math.Round(avgReworkRounds, 2),
            Math.Round(avgTaskDurationDays, 2),
            commentsByRole,
            commentsByAssignee,
            overduePlannedDateCount,
            tasksPerWeek,
            psiTaskCount,
            psiReshowCount,
            Math.Round(psiTaskSharePercent, 2),
            dismissedCommentsByRole,
            minorCommentCount,
            resolvedMinorCommentCount,
            Math.Round(avgMinorResolutionDays, 2),
            subTasksWithDeadline,
            subTasksMetDeadline,
            subTasksOverdue,
            Math.Round(deadlineCompliancePercent, 2)));
    }
}
