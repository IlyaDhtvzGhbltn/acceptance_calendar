using System.Linq.Expressions;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Application.Features.Dashboard.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Dashboard.Queries.GetDashboard;

public sealed class GetDashboardQueryHandler
    : IRequestHandler<GetDashboardQuery, Result<DashboardDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public GetDashboardQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    // Единая проекция задачи для всех секций дашборда (EF транслирует Expression в SQL).
    private static readonly Expression<Func<AcceptanceTask, TaskDto>> ToTaskDto = t => new TaskDto(
        t.Id, t.StageId, t.Stage.ContractId,
        t.Stage.Contract.Number, t.Stage.Contract.SystemName, t.Stage.Name,
        t.PlannedStartDate, t.PlannedEndDate,
        t.DesiredStartDate, t.DesiredEndDate, t.ActualEndDate,
        t.IsFinalDate, t.Status.ToString(), t.RejectionComment,
        t.CreatedById, t.CreatedBy.FullName,
        t.ValidatedBy != null ? t.ValidatedBy.FullName : null,
        t.ValidatedAt, t.ParentTaskId, t.RootTaskId, t.CreatedAt, false);

    public async Task<Result<DashboardDto>> Handle(
        GetDashboardQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;
        var role = _currentUser.Role;

        return role switch
        {
            RoleNames.RP => await BuildRpDashboard(userId, cancellationToken),
            RoleNames.MP => await BuildMpDashboard(cancellationToken),
            RoleNames.Admin => await BuildAdminDashboard(cancellationToken),
            _ => await BuildExecutorDashboard(userId, cancellationToken)
        };
    }

    private async Task<Result<DashboardDto>> BuildRpDashboard(
        Guid userId, CancellationToken ct)
    {
        var myContracts = await _context.Contracts.AsNoTracking()
            .Where(c => c.OwnerId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .Select(c => new ContractDto(
                c.Id, c.Number, c.EisLink, c.SystemName,
                c.Kind.ToString(), c.Status.ToString(),
                c.Owner.FullName, c.Stages.Count, c.CreatedAt))
            .ToListAsync(ct);

        var today = _dateTimeProvider.Today;
        var in14Days = today.AddDays(14);

        var nonTerminalStatuses = new[]
        {
            TaskStatus.PendingValidation,
            TaskStatus.ValidationRejected,
            TaskStatus.Approved,
            TaskStatus.Validated,
            TaskStatus.Active
        };

        var upcomingTasks = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Stage.Contract.OwnerId == userId
                && t.PlannedStartDate >= today
                && t.PlannedStartDate <= in14Days
                && nonTerminalStatuses.Contains(t.Status))
            .OrderBy(t => t.PlannedStartDate)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        var openComments = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Stage.Contract.OwnerId == userId
                && t.Status == TaskStatus.HasComments)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        // Незакрытые мелкие замечания (приёмка-с-замечаниями): задачи РП с состоявшейся приёмкой
        // (этап завершён либо для ГК с ПСИ вошёл в ПСИ-фазу) и Minor-подзадачей HasComments, чьё
        // устранение не принято МП/Админом (!= Accepted). Статус-гейт отсекает CommentsReview
        // (приёмки нет), st.Status — снятые вето (→ Approved). Ушедшие в круг (тоже HasComments)
        // в гейт не попадают (как в TaskCompletionService.HasUnresolvedMinorCommentsAsync).
        Expression<Func<AcceptanceTask, bool>> hasOpenMinor = t =>
            t.Stage.Contract.OwnerId == userId
            && (t.Status == TaskStatus.Completed
                || t.Status == TaskStatus.PsiPendingPlanning
                || t.Status == TaskStatus.PsiDatesPendingValidation
                || t.Status == TaskStatus.PsiScheduled)
            && t.SubTasks.Any(st => st.Status == SubTaskStatus.HasComments
                && st.Severity == SubTaskSeverity.Minor
                && st.RemediationState != RemediationState.Accepted);

        var openMinorComments = await _context.AcceptanceTasks.AsNoTracking()
            .Where(hasOpenMinor)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        var openMinorCommentsCount = await _context.AcceptanceTasks.CountAsync(hasOpenMinor, ct);

        // Отклонённые на валидации ждут переотправки РП. Дат ещё нет (МП назначает при
        // согласовании), поэтому в «Ближайшие задачи» не попадают.
        Expression<Func<AcceptanceTask, bool>> isRejected = t =>
            t.Stage.Contract.OwnerId == userId
            && t.Status == TaskStatus.ValidationRejected;

        var rejectedTasks = await _context.AcceptanceTasks.AsNoTracking()
            .Where(isRejected)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        var rejectedTasksCount = await _context.AcceptanceTasks.CountAsync(isRejected, ct);

        return Result.Success(new DashboardDto(
            MyContracts: myContracts,
            UpcomingTasks: upcomingTasks,
            OpenComments: openComments,
            ValidationQueue: null,
            ValidationQueueCount: null,
            ApprovedAwaitingDistribution: null,
            MyPendingSubTasks: null,
            Stats: null,
            OpenMinorComments: openMinorComments,
            OpenMinorCommentsCount: openMinorCommentsCount,
            RejectedTasks: rejectedTasks,
            RejectedTasksCount: rejectedTasksCount));
    }

    private async Task<Result<DashboardDto>> BuildMpDashboard(CancellationToken ct)
    {
        var (validationQueue, validationQueueCount, approvedAwaitingDistribution, approvedAwaitingDistributionCount) =
            await GetMpSections(ct);
        var (commentsReviewQueue, commentsReviewQueueCount, psiQueue, psiQueueCount) =
            await GetMpV3Sections(ct);

        return Result.Success(new DashboardDto(
            MyContracts: null,
            UpcomingTasks: null,
            OpenComments: null,
            ValidationQueue: validationQueue,
            ValidationQueueCount: validationQueueCount,
            ApprovedAwaitingDistribution: approvedAwaitingDistribution,
            MyPendingSubTasks: null,
            Stats: null,
            CommentsReviewQueue: commentsReviewQueue,
            CommentsReviewQueueCount: commentsReviewQueueCount,
            PsiQueue: psiQueue,
            PsiQueueCount: psiQueueCount,
            ApprovedAwaitingDistributionCount: approvedAwaitingDistributionCount));
    }

    private async Task<Result<DashboardDto>> BuildExecutorDashboard(
        Guid userId, CancellationToken ct)
    {
        var pendingSubTasks = await _context.SubTasks.AsNoTracking()
            .Where(st => st.AssigneeId == userId && st.Status == SubTaskStatus.Pending)
            .OrderByDescending(st => st.CreatedAt)
            .Take(10)
            .Select(st => new DashboardSubTaskDto(
                st.Id,
                st.TaskId,
                st.Role.ToString(),
                st.Title,
                st.Status.ToString(),
                st.Task.Stage.Contract.Number,
                st.Task.Stage.Contract.SystemName,
                st.Task.Stage.Name,
                st.CreatedAt))
            .ToListAsync(ct);

        return Result.Success(new DashboardDto(
            MyContracts: null,
            UpcomingTasks: null,
            OpenComments: null,
            ValidationQueue: null,
            ValidationQueueCount: null,
            ApprovedAwaitingDistribution: null,
            MyPendingSubTasks: pendingSubTasks,
            Stats: null));
    }

    private async Task<Result<DashboardDto>> BuildAdminDashboard(CancellationToken ct)
    {
        var openContracts = await _context.Contracts
            .CountAsync(c => c.Status == ContractStatus.Open, ct);
        var closedContracts = await _context.Contracts
            .CountAsync(c => c.Status == ContractStatus.Closed, ct);
        var tasksInProgress = await _context.AcceptanceTasks
            .CountAsync(t => t.Status == TaskStatus.Active, ct);
        var completedTasks = await _context.AcceptanceTasks
            .CountAsync(t => t.Status == TaskStatus.Completed, ct);

        var avg = await _context.AcceptanceTasks.AsNoTracking()
            .AverageReworkRoundsAsync(_context.AcceptanceTasks.AsNoTracking(), ct);

        var (validationQueue, validationQueueCount, approvedAwaitingDistribution, approvedAwaitingDistributionCount) =
            await GetMpSections(ct);
        var (commentsReviewQueue, commentsReviewQueueCount, psiQueue, psiQueueCount) =
            await GetMpV3Sections(ct);

        var stats = new DashboardStatsDto(
            openContracts, closedContracts, tasksInProgress, completedTasks, avg);

        return Result.Success(new DashboardDto(
            MyContracts: null,
            UpcomingTasks: null,
            OpenComments: null,
            ValidationQueue: validationQueue,
            ValidationQueueCount: validationQueueCount,
            ApprovedAwaitingDistribution: approvedAwaitingDistribution,
            MyPendingSubTasks: null,
            Stats: stats,
            CommentsReviewQueue: commentsReviewQueue,
            CommentsReviewQueueCount: commentsReviewQueueCount,
            PsiQueue: psiQueue,
            PsiQueueCount: psiQueueCount,
            ApprovedAwaitingDistributionCount: approvedAwaitingDistributionCount));
    }

    private async Task<(List<TaskDto> ValidationQueue, int ValidationQueueCount,
        List<TaskDto> ApprovedAwaitingDistribution, int ApprovedAwaitingDistributionCount)>
        GetMpSections(CancellationToken ct)
    {
        var validationQueueCount = await _context.AcceptanceTasks
            .CountAsync(t => t.Status == TaskStatus.PendingValidation, ct);

        var validationQueue = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Status == TaskStatus.PendingValidation)
            .OrderBy(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        // Утверждённые ждут раздачи подзадач МП (Approved → Validated/Active). Подзадачи уже
        // автосозданы — признак «ждёт раздачи» статус, не их отсутствие.
        var awaitingDistribution = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Status == TaskStatus.Approved)
            .OrderBy(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        var awaitingDistributionCount = await _context.AcceptanceTasks
            .CountAsync(t => t.Status == TaskStatus.Approved, ct);

        return (validationQueue, validationQueueCount, awaitingDistribution, awaitingDistributionCount);
    }

    // V3.7-секции МП/Админа: «Проверка замечаний» (легитимность) и «ПСИ» (стадия ПСИ).
    private async Task<(List<TaskDto> CommentsReviewQueue, int CommentsReviewQueueCount,
        List<TaskDto> PsiQueue, int PsiQueueCount)> GetMpV3Sections(CancellationToken ct)
    {
        var commentsReviewQueue = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Status == TaskStatus.CommentsReview)
            .OrderBy(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        var commentsReviewQueueCount = await _context.AcceptanceTasks
            .CountAsync(t => t.Status == TaskStatus.CommentsReview, ct);

        var psiStatuses = new[]
        {
            TaskStatus.PsiPendingPlanning,
            TaskStatus.PsiDatesPendingValidation,
            TaskStatus.PsiScheduled
        };

        var psiQueue = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => psiStatuses.Contains(t.Status))
            .OrderBy(t => t.CreatedAt)
            .Take(10)
            .Select(ToTaskDto)
            .ToListAsync(ct);

        var psiQueueCount = await _context.AcceptanceTasks
            .CountAsync(t => psiStatuses.Contains(t.Status), ct);

        return (commentsReviewQueue, commentsReviewQueueCount, psiQueue, psiQueueCount);
    }
}
