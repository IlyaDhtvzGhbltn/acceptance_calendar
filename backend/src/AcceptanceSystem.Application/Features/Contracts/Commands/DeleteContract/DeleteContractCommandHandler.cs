using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.DeleteContract;

public sealed class DeleteContractCommandHandler
    : IRequestHandler<DeleteContractCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly ICascadeDeleteService _cascade;

    public DeleteContractCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        ICascadeDeleteService cascade)
    {
        _context = context;
        _currentUser = currentUser;
        _cascade = cascade;
    }

    public async Task<Result> Handle(
        DeleteContractCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.RP or RoleNames.Admin))
            return Result.Failure(Error.ContractAccessDenied);

        var contract = await _context.Contracts
            .FirstOrDefaultAsync(c => c.Id == request.ContractId, cancellationToken);

        if (contract is null)
            return Result.Failure(Error.ContractNotFound);

        if (_currentUser.Role == RoleNames.RP && contract.OwnerId != _currentUser.UserId)
            return Result.Failure(Error.ContractAccessDenied);

        var hasActiveTasks = await _context.AcceptanceTasks.AnyAsync(
            t => t.Stage.ContractId == request.ContractId
                 && t.Status != TaskStatus.Completed
                 && t.Status != TaskStatus.HasComments
                 && t.Status != TaskStatus.Cancelled,
            cancellationToken);

        if (hasActiveTasks)
            return Result.Failure(Error.ContractHasActiveTasks);

        // Каскадный soft-delete детей: интерцептор не каскадит FK, иначе осиротевшие задачи
        // (Completed/HasComments с датами) продолжат блокировать слоты — SlotBlockingService
        // фильтрует по DeletedAt задачи, не зная о контракте.
        var stages = await _context.Stages
            .Where(s => s.ContractId == contract.Id)
            .ToListAsync(cancellationToken);

        await _cascade.DeleteStageChildrenAsync(stages.Select(s => s.Id).ToList(), cancellationToken);

        _context.Stages.RemoveRange(stages);
        _context.Contracts.Remove(contract);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
