using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasksBoard;

public sealed class GetTasksBoardQueryHandler
    : IRequestHandler<GetTasksBoardQuery, Result<IReadOnlyList<TaskBoardColumnDto>>>
{
    private static readonly Dictionary<string, TaskStatus[]> ColumnsByRole = new()
    {
        [RoleNames.MP] = [TaskStatus.PendingValidation, TaskStatus.ValidationRejected, TaskStatus.Approved, TaskStatus.Validated, TaskStatus.Active, TaskStatus.CommentsReview, TaskStatus.PsiPendingPlanning, TaskStatus.PsiDatesPendingValidation, TaskStatus.PsiScheduled, TaskStatus.HasComments, TaskStatus.Completed],
        [RoleNames.Admin] = [TaskStatus.PendingValidation, TaskStatus.ValidationRejected, TaskStatus.Approved, TaskStatus.Validated, TaskStatus.Active, TaskStatus.CommentsReview, TaskStatus.PsiPendingPlanning, TaskStatus.PsiDatesPendingValidation, TaskStatus.PsiScheduled, TaskStatus.HasComments, TaskStatus.Completed],
        [RoleNames.RP] = [TaskStatus.PendingValidation, TaskStatus.ValidationRejected, TaskStatus.Validated, TaskStatus.Active, TaskStatus.PsiPendingPlanning, TaskStatus.PsiDatesPendingValidation, TaskStatus.PsiScheduled, TaskStatus.HasComments, TaskStatus.Completed],
        [RoleNames.SRE] = [TaskStatus.Validated, TaskStatus.Active, TaskStatus.HasComments, TaskStatus.Completed],
        [RoleNames.Analyst] = [TaskStatus.Validated, TaskStatus.Active, TaskStatus.HasComments, TaskStatus.Completed],
        [RoleNames.ReleaseManager] = [TaskStatus.Validated, TaskStatus.Active, TaskStatus.HasComments, TaskStatus.Completed],
    };

    private static readonly Dictionary<TaskStatus, string> StatusLabels = new()
    {
        [TaskStatus.PendingValidation] = "Ожидает валидации",
        [TaskStatus.ValidationRejected] = "Отклонена",
        [TaskStatus.Approved] = "Утверждена",
        [TaskStatus.Validated] = "Валидирована",
        [TaskStatus.Active] = "Активна",
        [TaskStatus.CommentsReview] = "Проверка замечаний",
        [TaskStatus.PsiPendingPlanning] = "ПСИ: планирование дат",
        [TaskStatus.PsiDatesPendingValidation] = "ПСИ: даты на согласовании",
        [TaskStatus.PsiScheduled] = "ПСИ назначено",
        [TaskStatus.HasComments] = "Есть замечания",
        [TaskStatus.Completed] = "Завершена",
    };

    private const int MaxTasksPerColumn = 50;

    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetTasksBoardQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<TaskBoardColumnDto>>> Handle(
        GetTasksBoardQuery request,
        CancellationToken cancellationToken)
    {
        if (!ColumnsByRole.TryGetValue(_currentUser.Role, out var columns))
            return Result.Success<IReadOnlyList<TaskBoardColumnDto>>(Array.Empty<TaskBoardColumnDto>());

        var statusSet = columns.ToHashSet();
        var completedCutoff = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));

        var query = _context.AcceptanceTasks.AsNoTracking()
            .Where(t => statusSet.Contains(t.Status))
            .Where(t => t.Status != TaskStatus.Completed || t.PlannedEndDate >= completedCutoff)
            // Вытеснённые кругом доработки родители представлены активным хвостом цепочки — не дублируем.
            .ExcludeSupersededByRework(_context.AcceptanceTasks);

        query = await query.WhereVisibleToAsync(_context, _currentUser, cancellationToken);

        var isRp = _currentUser.Role == RoleNames.RP;
        var currentUserId = _currentUser.UserId;
        var isExecutorRole = _currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager;

        IQueryable<AcceptanceTask> taskQuery = query
            .Include(t => t.Stage).ThenInclude(s => s.Contract)
            .Include(t => t.CreatedBy);

        // РП получает на доске пустую сводку подзадач (см. проекцию ниже) — лишний JOIN не грузим.
        if (!isRp)
        {
            taskQuery = taskQuery
                .Include(t => t.SubTasks.Where(st => st.DeletedAt == null))
                    .ThenInclude(st => st.Assignee);
        }

        var tasks = await taskQuery
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = new List<TaskBoardColumnDto>();

        // Cap per-column применяется в памяти: TOP-N на колонку в SQL требует window-функции
        // (трансляция на Npgsql не верифицирована), а набор ограничен отсечкой Completed за 30 дней.
        foreach (var status in columns)
        {
            var columnTasks = tasks
                .Where(t => t.Status == status)
                .Take(MaxTasksPerColumn)
                .Select(t => new TaskBoardItemDto(
                    t.Id,
                    t.Stage.Contract.Number,
                    t.Stage.Contract.SystemName,
                    t.Stage.Name,
                    t.PlannedStartDate,
                    t.PlannedEndDate,
                    t.Status.ToString(),
                    t.CreatedBy.FullName,
                    t.ParentTaskId,
                    isExecutorRole || t.CreatedById == currentUserId,
                    isRp
                        ? Array.Empty<SubTaskSummaryDto>()
                        : t.SubTasks
                            .OrderBy(st => st.CreatedAt)
                            .Select(st => new SubTaskSummaryDto(
                                st.Id,
                                st.Role.ToString(),
                                st.Assignee.FullName,
                                st.Status.ToString(),
                                st.Comment,
                                st.AssigneeId))
                            .ToList()))
                .ToList();

            result.Add(new TaskBoardColumnDto(
                status.ToString(),
                StatusLabels.GetValueOrDefault(status, status.ToString()),
                columnTasks));
        }

        return Result.Success<IReadOnlyList<TaskBoardColumnDto>>(result);
    }
}
