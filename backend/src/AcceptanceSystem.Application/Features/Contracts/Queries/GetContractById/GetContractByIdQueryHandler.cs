using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContractById;

public sealed class GetContractByIdQueryHandler
    : IRequestHandler<GetContractByIdQuery, Result<ContractDetailDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetContractByIdQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<ContractDetailDto>> Handle(
        GetContractByIdQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;
        var role = _currentUser.Role;

        if (role == RoleNames.RP)
        {
            var contract = await _context.Contracts
                .Where(c => c.Id == request.ContractId)
                .Select(c => new { c.OwnerId })
                .FirstOrDefaultAsync(cancellationToken);

            if (contract is null)
                return Result.Failure<ContractDetailDto>(Error.ContractNotFound);

            if (contract.OwnerId != userId)
                return Result.Failure<ContractDetailDto>(Error.ContractAccessDenied);
        }
        else if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AnyAsync(
                st => st.Task.Stage.ContractId == request.ContractId
                      && st.AssigneeId == userId,
                cancellationToken);

            if (!hasSubTasks)
                return Result.Failure<ContractDetailDto>(Error.ContractAccessDenied);
        }
        else
        {
            var exists = await _context.Contracts.AnyAsync(
                c => c.Id == request.ContractId, cancellationToken);
            if (!exists)
                return Result.Failure<ContractDetailDto>(Error.ContractNotFound);
        }

        return Result.Success(
            await _context.ProjectContractDetailDtoAsync(request.ContractId, cancellationToken));
    }
}
