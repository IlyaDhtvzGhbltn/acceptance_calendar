using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.UpdateContract;

public sealed class UpdateContractCommandHandler
    : IRequestHandler<UpdateContractCommand, Result<ContractDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateContractCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<ContractDto>> Handle(
        UpdateContractCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.RP or RoleNames.MP or RoleNames.Admin))
            return Result.Failure<ContractDto>(Error.ContractAccessDenied);

        var contract = await _context.Contracts
            .FirstOrDefaultAsync(c => c.Id == request.ContractId, cancellationToken);

        if (contract is null)
            return Result.Failure<ContractDto>(Error.ContractNotFound);

        if (_currentUser.Role == RoleNames.RP && contract.OwnerId != _currentUser.UserId)
            return Result.Failure<ContractDto>(Error.ContractAccessDenied);

        // Домен тримит Number при сохранении — сверяем уникальность по той же нормализованной форме,
        // иначе номер с пробелом обходит проверку и падает на уникальном индексе.
        var number = request.Number.Trim();
        var numberTaken = await _context.Contracts
            .AnyAsync(c => c.Number == number && c.Id != request.ContractId, cancellationToken);

        if (numberTaken)
            return Result.Failure<ContractDto>(Error.ContractNumberAlreadyExists);

        contract.Update(request.Number, request.EisLink, request.SystemName, request.Kind);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectContractDtoAsync(contract.Id, cancellationToken));
    }
}
