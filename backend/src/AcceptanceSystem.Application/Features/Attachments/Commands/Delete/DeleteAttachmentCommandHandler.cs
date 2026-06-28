using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Delete;

public sealed class DeleteAttachmentCommandHandler
    : IRequestHandler<DeleteAttachmentCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly IAttachmentAccessResolver _accessResolver;
    private readonly ICascadeDeleteService _cascade;

    public DeleteAttachmentCommandHandler(
        IApplicationDbContext context,
        IAttachmentAccessResolver accessResolver,
        ICascadeDeleteService cascade)
    {
        _context = context;
        _accessResolver = accessResolver;
        _cascade = cascade;
    }

    public async Task<Result> Handle(DeleteAttachmentCommand request, CancellationToken ct)
    {
        var attachment = await _context.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);

        if (attachment is null)
            return Result.Failure(Error.FileNotFound);

        // Доступ зависит от уровня владельца и (для РП) статуса задачи — проверяем после загрузки.
        var access = await _accessResolver.CheckDeleteAccessAsync(attachment, ct);
        if (access.IsFailure)
            return access;

        // Снимаем раздачи файла по подзадачам: иначе висячий SubTaskAttachmentLink проецирует
        // Attachment.Id из NULL и ломает вкладку «Подзадачи».
        await _cascade.DeleteAttachmentLinksAsync(new[] { attachment.Id }, ct);

        _context.Attachments.Remove(attachment);
        await _context.SaveChangesAsync(ct);

        return Result.Success();
    }
}
