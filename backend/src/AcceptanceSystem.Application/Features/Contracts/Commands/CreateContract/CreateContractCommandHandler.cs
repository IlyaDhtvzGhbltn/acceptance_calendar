using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.CreateContract;

public sealed class CreateContractCommandHandler
    : IRequestHandler<CreateContractCommand, Result<ContractDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public CreateContractCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<ContractDto>> Handle(
        CreateContractCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.RP or RoleNames.Admin))
            return Result.Failure<ContractDto>(Error.ContractAccessDenied);

        // Домен тримит Number при сохранении — сверяем уникальность по той же нормализованной форме.
        var number = request.Number.Trim();
        var numberExists = await _context.Contracts
            .AnyAsync(c => c.Number == number, cancellationToken);

        if (numberExists)
            return Result.Failure<ContractDto>(Error.ContractNumberAlreadyExists);

        var contract = Contract.Create(
            request.Number, request.EisLink, request.SystemName,
            request.Kind, _currentUser.UserId);

        _context.Contracts.Add(contract);

        for (var i = 0; i < request.Stages.Count; i++)
        {
            var item = request.Stages[i];
            var stage = Stage.Create(contract.Id, i + 1, item.Name, item.PlannedDate);
            _context.Stages.Add(stage);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectContractDtoAsync(contract.Id, cancellationToken));
    }
}
