using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Stages.Commands.CreateStage;

public sealed class CreateStageCommandHandler
    : IRequestHandler<CreateStageCommand, Result<StageDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public CreateStageCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<StageDto>> Handle(
        CreateStageCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<StageDto>(Error.StageAccessDenied);

        var contractExists = await _context.Contracts
            .AnyAsync(c => c.Id == request.ContractId, cancellationToken);

        if (!contractExists)
            return Result.Failure<StageDto>(Error.ContractNotFound);

        var maxOrder = await _context.Stages
            .Where(s => s.ContractId == request.ContractId)
            .MaxAsync(s => (int?)s.OrderNumber, cancellationToken) ?? 0;

        var stage = Stage.Create(request.ContractId, maxOrder + 1, request.Name, request.PlannedDate);

        _context.Stages.Add(stage);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new StageDto(
            stage.Id, stage.ContractId, stage.OrderNumber,
            stage.Name, stage.PlannedDate, stage.IsCompleted, stage.CreatedAt));
    }
}
