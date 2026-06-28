using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Roadmap.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Roadmap.Queries.GetRoadmap;

public sealed class GetRoadmapQueryHandler
    : IRequestHandler<GetRoadmapQuery, Result<RoadmapDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetRoadmapQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<RoadmapDto>> Handle(
        GetRoadmapQuery request,
        CancellationToken cancellationToken)
    {
        // На карту попадают только задачи с назначенными датами (после согласования) — как в календаре.
        var query = _context.Contracts
            .AsNoTracking()
            .Where(c => c.Stages.Any(s => s.Tasks.Any(t =>
                t.PlannedStartDate != null && t.PlannedEndDate != null
                && t.Status != TaskStatus.Cancelled && t.DeletedAt == null)));

        // РП ограничен своими ГК; МП и Админ видят все.
        if (_currentUser.Role == RoleNames.RP)
            query = query.Where(c => c.OwnerId == _currentUser.UserId);

        var contracts = await query
            .OrderBy(c => c.Stages
                .SelectMany(s => s.Tasks)
                .Where(t => t.PlannedStartDate != null && t.PlannedEndDate != null
                         && t.Status != TaskStatus.Cancelled && t.DeletedAt == null)
                .Min(t => t.PlannedStartDate))
            .Select(c => new RoadmapContractDto(
                c.Id,
                c.Number,
                c.SystemName,
                c.Kind.ToString(),
                c.Owner.FullName,
                c.Stages.SelectMany(s => s.Tasks)
                    .Where(t => t.PlannedStartDate != null && t.PlannedEndDate != null
                             && t.Status != TaskStatus.Cancelled && t.DeletedAt == null)
                    .Min(t => t.PlannedStartDate),
                c.Stages.SelectMany(s => s.Tasks)
                    .Where(t => t.PlannedStartDate != null && t.PlannedEndDate != null
                             && t.Status != TaskStatus.Cancelled && t.DeletedAt == null)
                    .Max(t => t.PlannedEndDate),
                c.Stages.SelectMany(s => s.Tasks)
                    .Where(t => t.PlannedStartDate != null && t.PlannedEndDate != null
                             && t.Status != TaskStatus.Cancelled && t.DeletedAt == null)
                    .OrderBy(t => t.PlannedStartDate)
                    .Select(t => new RoadmapTaskDto(
                        t.Id,
                        c.Id,
                        t.Status.ToString(),
                        t.PlannedStartDate!.Value,
                        t.PlannedEndDate!.Value,
                        t.IsFinalDate,
                        t.Stage.OrderNumber,
                        t.IsPsiRound,
                        t.ParentTaskId != null))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return Result.Success(new RoadmapDto(contracts));
    }
}
