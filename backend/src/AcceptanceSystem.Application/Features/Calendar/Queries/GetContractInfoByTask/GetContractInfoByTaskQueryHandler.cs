using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetContractInfoByTask;

public sealed class GetContractInfoByTaskQueryHandler
    : IRequestHandler<GetContractInfoByTaskQuery, Result<ContractDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetContractInfoByTaskQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<ContractDto>> Handle(
        GetContractInfoByTaskQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;
        var role = _currentUser.Role;

        // Ролевой доступ к ГК задачи — как в GetContractByIdQueryHandler:
        // иначе любой по GUID задачи увидит реквизиты чужого ГК (EisLink, владелец).
        var access = await _context.AcceptanceTasks
            .Where(t => t.Id == request.TaskId && t.DeletedAt == null)
            .Select(t => new { t.Stage.ContractId, t.Stage.Contract.OwnerId })
            .FirstOrDefaultAsync(cancellationToken);

        if (access is null)
            return Result.Failure<ContractDto>(Error.TaskNotFound);

        if (role == RoleNames.RP)
        {
            if (access.OwnerId != userId)
                return Result.Failure<ContractDto>(Error.ContractAccessDenied);
        }
        else if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AnyAsync(
                st => st.Task.Stage.ContractId == access.ContractId && st.AssigneeId == userId,
                cancellationToken);

            if (!hasSubTasks)
                return Result.Failure<ContractDto>(Error.ContractAccessDenied);
        }

        var contract = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.Id == request.TaskId && t.DeletedAt == null)
            .Select(t => new ContractDto(
                t.Stage.Contract.Id,
                t.Stage.Contract.Number,
                t.Stage.Contract.EisLink,
                t.Stage.Contract.SystemName,
                t.Stage.Contract.Kind.ToString(),
                t.Stage.Contract.Status.ToString(),
                t.Stage.Contract.Owner.FullName,
                t.Stage.Contract.Stages.Count,
                t.Stage.Contract.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (contract is null)
            return Result.Failure<ContractDto>(Error.TaskNotFound);

        return Result.Success(contract);
    }
}
