using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Stages.Commands.UpdateStage;

public sealed class UpdateStageCommandHandler
    : IRequestHandler<UpdateStageCommand, Result<StageDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateStageCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<StageDto>> Handle(
        UpdateStageCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<StageDto>(Error.StageAccessDenied);

        var stage = await _context.Stages
            .FirstOrDefaultAsync(s => s.Id == request.StageId, cancellationToken);

        if (stage is null)
            return Result.Failure<StageDto>(Error.StageNotFound);

        if (stage.IsCompleted)
            return Result.Failure<StageDto>(Error.StageCompleted);

        stage.Update(request.Name, request.PlannedDate);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new StageDto(
            stage.Id, stage.ContractId, stage.OrderNumber,
            stage.Name, stage.PlannedDate, stage.IsCompleted, stage.CreatedAt));
    }
}
