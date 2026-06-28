using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasksByStage;

public sealed class GetTasksByStageQueryHandler
    : IRequestHandler<GetTasksByStageQuery, Result<IReadOnlyList<TaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetTasksByStageQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<TaskDto>>> Handle(
        GetTasksByStageQuery request,
        CancellationToken cancellationToken)
    {
        var stage = await _context.Stages.AsNoTracking()
            .Include(s => s.Contract)
            .FirstOrDefaultAsync(s => s.Id == request.StageId, cancellationToken);

        if (stage is null)
            return Result.Failure<IReadOnlyList<TaskDto>>(Error.StageNotFound);

        var role = _currentUser.Role;
        var userId = _currentUser.UserId;

        if (role == RoleNames.RP && stage.Contract.OwnerId != userId)
            return Result.Failure<IReadOnlyList<TaskDto>>(Error.ContractAccessDenied);

        if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AsNoTracking()
                .AnyAsync(st => st.Task.StageId == request.StageId
                                && st.AssigneeId == userId, cancellationToken);

            if (!hasSubTasks)
                return Result.Failure<IReadOnlyList<TaskDto>>(Error.StageAccessDenied);
        }

        var tasks = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.StageId == request.StageId)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new TaskDto(
                t.Id, t.StageId, t.Stage.ContractId,
                t.Stage.Contract.Number, t.Stage.Contract.SystemName, t.Stage.Name,
                t.PlannedStartDate, t.PlannedEndDate,
                t.DesiredStartDate, t.DesiredEndDate, t.ActualEndDate,
                t.IsFinalDate, t.Status.ToString(), t.RejectionComment,
                t.CreatedById, t.CreatedBy.FullName,
                t.ValidatedBy != null ? t.ValidatedBy.FullName : null,
                t.ValidatedAt,
                t.ParentTaskId, t.RootTaskId, t.CreatedAt, false))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<TaskDto>>(tasks);
    }
}
