using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Stages.Queries.GetStageById;

public sealed class GetStageByIdQueryHandler
    : IRequestHandler<GetStageByIdQuery, Result<StageDetailDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetStageByIdQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<StageDetailDto>> Handle(
        GetStageByIdQuery request, CancellationToken cancellationToken)
    {
        var stage = await _context.Stages.AsNoTracking()
            .Where(s => s.Id == request.StageId)
            .Select(s => new StageDetailDto(
                s.Id, s.ContractId, s.Contract.OwnerId,
                s.Contract.Number, s.Contract.SystemName,
                s.OrderNumber, s.Name, s.PlannedDate, s.IsCompleted, s.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (stage is null)
            return Result.Failure<StageDetailDto>(Error.StageNotFound);

        var role = _currentUser.Role;
        var userId = _currentUser.UserId;

        if (role == RoleNames.RP && stage.ContractOwnerId != userId)
            return Result.Failure<StageDetailDto>(Error.StageAccessDenied);

        if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AsNoTracking()
                .AnyAsync(st => st.Task.StageId == request.StageId
                                && st.AssigneeId == userId, cancellationToken);

            if (!hasSubTasks)
                return Result.Failure<StageDetailDto>(Error.StageAccessDenied);
        }

        return Result.Success(stage);
    }
}
