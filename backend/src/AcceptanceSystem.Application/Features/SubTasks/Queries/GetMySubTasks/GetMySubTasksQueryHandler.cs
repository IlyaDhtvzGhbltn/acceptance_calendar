using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Queries.GetMySubTasks;

public sealed class GetMySubTasksQueryHandler
    : IRequestHandler<GetMySubTasksQuery, Result<PagedList<MySubTaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetMySubTasksQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<MySubTaskDto>>> Handle(
        GetMySubTasksQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.SubTasks.AsNoTracking()
            .Where(st => st.AssigneeId == _currentUser.UserId);

        if (request.Status.HasValue)
            query = query.Where(st => st.Status == request.Status.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(st => st.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(st => new MySubTaskDto(
                st.Id, st.TaskId,
                st.Role.ToString(), st.Title, st.Status.ToString(),
                st.Comment,
                st.DecidedBy != null ? st.DecidedBy.FullName : null,
                st.DecidedAt, st.CreatedAt,
                st.Task.Stage.Contract.Number,
                st.Task.Stage.Contract.SystemName,
                st.Task.Stage.Name,
                st.Task.Status.ToString(),
                st.Task.PlannedStartDate,
                st.Task.PlannedEndDate))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedList<MySubTaskDto>(
            items, totalCount, request.Page, request.PageSize));
    }
}
