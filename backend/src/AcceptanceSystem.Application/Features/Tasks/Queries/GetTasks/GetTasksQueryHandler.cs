using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasks;

public sealed class GetTasksQueryHandler
    : IRequestHandler<GetTasksQuery, Result<PagedList<TaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetTasksQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<TaskDto>>> Handle(
        GetTasksQuery request,
        CancellationToken cancellationToken)
    {
        var query = await _context.AcceptanceTasks.AsNoTracking()
            .WhereVisibleToAsync(_context, _currentUser, cancellationToken);

        if (request.Status.HasValue)
            query = query.Where(t => t.Status == request.Status.Value);

        if (request.StatusGroup == "Active")
            query = query.Where(t => t.Status != Domain.Enums.TaskStatus.Completed
                                  && t.Status != Domain.Enums.TaskStatus.Cancelled);
        else if (request.StatusGroup == "Completed")
            query = query.Where(t => t.Status == Domain.Enums.TaskStatus.Completed
                                  || t.Status == Domain.Enums.TaskStatus.Cancelled);

        var currentUserId = _currentUser.UserId;
        var isExecutorRole = _currentUser.Role
            is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager;

        // Вытеснённые кругом доработки родители представлены активным хвостом цепочки — не дублируем.
        query = query.ExcludeSupersededByRework(_context.AcceptanceTasks);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            // Очередь валидаций — FIFO: старейшие (дольше всех ждущие) сверху, в т.ч. между страницами.
            .OrderBy(t => t.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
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
                isExecutorRole || t.CreatedById == currentUserId))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedList<TaskDto>(
            items, totalCount, request.Page, request.PageSize));
    }
}
