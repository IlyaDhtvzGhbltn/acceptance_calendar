using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Stages.Queries.GetStagesByContract;

public sealed class GetStagesByContractQueryHandler
    : IRequestHandler<GetStagesByContractQuery, Result<IReadOnlyList<StageDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetStagesByContractQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<StageDto>>> Handle(
        GetStagesByContractQuery request,
        CancellationToken cancellationToken)
    {
        var contract = await _context.Contracts.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.ContractId, cancellationToken);

        if (contract is null)
            return Result.Failure<IReadOnlyList<StageDto>>(Error.ContractNotFound);

        var role = _currentUser.Role;
        var userId = _currentUser.UserId;

        if (role == RoleNames.RP && contract.OwnerId != userId)
            return Result.Failure<IReadOnlyList<StageDto>>(Error.ContractAccessDenied);

        // Исполнители (SRE, Analyst, RM) получают доступ при наличии своих подзадач в любой задаче этапов ГК.
        if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AsNoTracking()
                .AnyAsync(st => st.Task.Stage.ContractId == request.ContractId
                                && st.AssigneeId == userId, cancellationToken);

            if (!hasSubTasks)
                return Result.Failure<IReadOnlyList<StageDto>>(Error.ContractAccessDenied);
        }

        // Незакрытые мелкие замечания по этапам — предикат идентичен гейту закрытия ГК
        // (TaskCompletionService.HasUnresolvedMinorCommentsAsync); держать в синхроне.
        var contractTaskIds = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Stage.ContractId == request.ContractId && t.Status != TaskStatus.Cancelled)
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

        // Подзадачи, унесённые в круг (на них ссылается ParentSubTaskId потомка): замечание
        // пересматривается в круге, на родителе не гейтит и в счётчик этапа не идёт.
        var supersededSubTaskIds = await _context.SubTasks.AsNoTracking()
            .Where(st => st.ParentSubTaskId != null && contractTaskIds.Contains(st.TaskId))
            .Select(st => st.ParentSubTaskId!.Value)
            .ToListAsync(cancellationToken);

        var minorByStage = await _context.SubTasks.AsNoTracking()
            .Where(st => contractTaskIds.Contains(st.TaskId)
                && !supersededSubTaskIds.Contains(st.Id)
                && st.Status == SubTaskStatus.HasComments
                && st.Severity == SubTaskSeverity.Minor
                && st.RemediationState != RemediationState.Accepted)
            .GroupBy(st => st.Task.StageId)
            .Select(g => new { StageId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StageId, x => x.Count, cancellationToken);

        var stages = (await _context.Stages.AsNoTracking()
                .Where(s => s.ContractId == request.ContractId)
                .OrderBy(s => s.OrderNumber)
                .ToListAsync(cancellationToken))
            .Select(s => new StageDto(
                s.Id, s.ContractId, s.OrderNumber,
                s.Name, s.PlannedDate, s.IsCompleted, s.CreatedAt)
            {
                OpenMinorCommentsCount = minorByStage.GetValueOrDefault(s.Id)
            })
            .ToList();

        return Result.Success<IReadOnlyList<StageDto>>(stages);
    }
}
