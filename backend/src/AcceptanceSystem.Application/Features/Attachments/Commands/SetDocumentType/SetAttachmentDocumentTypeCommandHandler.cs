using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.SetDocumentType;

public sealed class SetAttachmentDocumentTypeCommandHandler
    : IRequestHandler<SetAttachmentDocumentTypeCommand, Result<AttachmentDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public SetAttachmentDocumentTypeCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<AttachmentDto>> Handle(
        SetAttachmentDocumentTypeCommand request, CancellationToken ct)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<AttachmentDto>(Error.FileAccessDenied);

        var attachment = await _context.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);

        if (attachment is null)
            return Result.Failure<AttachmentDto>(Error.FileNotFound);

        if (attachment.OwnerType != AttachmentOwnerType.Task)
            return Result.Failure<AttachmentDto>(Error.AttachmentNotTaskDocument);

        if (request.DocumentTypeId is { } documentTypeId)
        {
            var typeExists = await _context.DocumentTypes
                .AnyAsync(d => d.Id == documentTypeId, ct);
            if (!typeExists)
                return Result.Failure<AttachmentDto>(Error.DocumentTypeNotFound);
        }

        attachment.SetDocumentType(request.DocumentTypeId);
        await _context.SaveChangesAsync(ct);

        var dto = await _context.ProjectAttachmentDtoAsync(attachment.Id, ct);
        return Result.Success(dto);
    }
}
