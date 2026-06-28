using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Stages.Commands.DeleteStage;

public sealed class DeleteStageCommandHandler
    : IRequestHandler<DeleteStageCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly ICascadeDeleteService _cascade;

    public DeleteStageCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        ICascadeDeleteService cascade)
    {
        _context = context;
        _currentUser = currentUser;
        _cascade = cascade;
    }

    public async Task<Result> Handle(
        DeleteStageCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure(Error.StageAccessDenied);

        var stage = await _context.Stages
            .FirstOrDefaultAsync(s => s.Id == request.StageId, cancellationToken);

        if (stage is null)
            return Result.Failure(Error.StageNotFound);

        var hasActiveTasks = await _context.AcceptanceTasks.AnyAsync(
            t => t.StageId == stage.Id
                 && t.Status != TaskStatus.Completed
                 && t.Status != TaskStatus.HasComments
                 && t.Status != TaskStatus.Cancelled,
            cancellationToken);

        if (hasActiveTasks)
            return Result.Failure(Error.StageHasActiveTasks);

        // Каскадно гасим детей: иначе осиротевшие Completed/HasComments-задачи бессрочно блокируют
        // слоты, оставаясь невидимыми (SlotBlockingService не знает об этапе).
        await _cascade.DeleteStageChildrenAsync(new[] { stage.Id }, cancellationToken);

        _context.Stages.Remove(stage);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
