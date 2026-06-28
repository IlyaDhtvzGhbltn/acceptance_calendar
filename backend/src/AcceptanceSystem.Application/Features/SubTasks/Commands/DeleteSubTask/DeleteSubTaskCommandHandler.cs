using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.DeleteSubTask;

public sealed class DeleteSubTaskCommandHandler
    : IRequestHandler<DeleteSubTaskCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public DeleteSubTaskCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        DeleteSubTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure(Error.SubTaskAccessDenied);

        var subTask = await _context.SubTasks
            .Include(st => st.Task)
            .FirstOrDefaultAsync(st => st.Id == request.SubTaskId, cancellationToken);

        if (subTask is null)
            return Result.Failure(Error.SubTaskNotFound);

        // Удалять можно только черновик раздачи: задача ещё в работе и подзадача не решена.
        // Иначе удаление решённой подзадачи форс-закрыло бы задачу мимо круга доработки. Как в
        // SaveAssignment, правка раздачи статус задачи не двигает — завершение остаётся за решением
        // последней подзадачи (MakeDecision), а не за её удалением.
        if (subTask.Task.Status is not (TaskStatus.Approved or TaskStatus.Validated or TaskStatus.Active))
            return Result.Failure(Error.TaskAssignmentNotEditable);

        if (subTask.Status != SubTaskStatus.Pending)
            return Result.Failure(Error.SubTaskNotPending);

        // soft-delete каскадом не покрывается — снимаем связи явно, иначе остаются висячие.
        var links = await _context.SubTaskAttachmentLinks
            .Where(l => l.SubTaskId == subTask.Id)
            .ToListAsync(cancellationToken);
        _context.SubTaskAttachmentLinks.RemoveRange(links);

        subTask.MarkDeleted();
        _context.SubTasks.Remove(subTask);

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
