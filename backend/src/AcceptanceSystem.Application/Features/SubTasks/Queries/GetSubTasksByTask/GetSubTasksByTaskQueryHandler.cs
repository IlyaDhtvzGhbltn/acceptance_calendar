using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Queries.GetSubTasksByTask;

public sealed class GetSubTasksByTaskQueryHandler
    : IRequestHandler<GetSubTasksByTaskQuery, Result<IReadOnlyList<SubTaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetSubTasksByTaskQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<SubTaskDto>>> Handle(
        GetSubTasksByTaskQuery request,
        CancellationToken cancellationToken)
    {
        var taskExists = await _context.AcceptanceTasks
            .AnyAsync(t => t.Id == request.TaskId, cancellationToken);

        if (!taskExists)
            return Result.Failure<IReadOnlyList<SubTaskDto>>(Error.TaskNotFound);

        if (_currentUser.Role == RoleNames.RP)
            return Result.Success<IReadOnlyList<SubTaskDto>>(Array.Empty<SubTaskDto>());

        var query = _context.SubTasks.AsNoTracking()
            .Where(st => st.TaskId == request.TaskId);

        if (_currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
            query = query.Where(st => st.AssigneeId == _currentUser.UserId);

        var dtos = await query
            .ProjectSubTaskDtos(_context)
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<SubTaskDto>>(dtos);
    }
}
