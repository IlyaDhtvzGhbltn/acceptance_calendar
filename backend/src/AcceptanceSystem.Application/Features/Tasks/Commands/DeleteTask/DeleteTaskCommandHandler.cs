using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.DeleteTask;

public sealed class DeleteTaskCommandHandler
    : IRequestHandler<DeleteTaskCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly ICascadeDeleteService _cascade;

    public DeleteTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        ICascadeDeleteService cascade)
    {
        _context = context;
        _currentUser = currentUser;
        _cascade = cascade;
    }

    public async Task<Result> Handle(
        DeleteTaskCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks
            .Include(t => t.Stage)
                .ThenInclude(s => s.Contract)
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure(Error.TaskNotFound);

        if (_currentUser.Role == RoleNames.RP && task.Stage.Contract.OwnerId != _currentUser.UserId)
            return Result.Failure(Error.TaskAccessDenied);

        if (task.Status == TaskStatus.Completed)
            return Result.Failure(Error.TaskCannotModify);

        // Каскадно гасим детей задачи: иначе осиротевшие подзадачи всплывают в GetMySubTasks,
        // а висячие связи раздачи ломают проекцию вкладки «Подзадачи».
        await _cascade.DeleteTaskChildrenAsync(new[] { task.Id }, cancellationToken);

        _context.AcceptanceTasks.Remove(task);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
