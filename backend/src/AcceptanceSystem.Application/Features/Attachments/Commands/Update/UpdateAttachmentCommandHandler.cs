using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Update;

public sealed class UpdateAttachmentCommandHandler
    : IRequestHandler<UpdateAttachmentCommand, Result<AttachmentDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IFileStorage _fileStorage;
    private readonly ILogger<UpdateAttachmentCommandHandler> _logger;

    public UpdateAttachmentCommandHandler(
        IApplicationDbContext context,
        IFileStorage fileStorage,
        ILogger<UpdateAttachmentCommandHandler> logger)
    {
        _context = context;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<Result<AttachmentDto>> Handle(
        UpdateAttachmentCommand request, CancellationToken ct)
    {
        var attachment = await _context.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);

        if (attachment is null)
            return Result.Failure<AttachmentDto>(Error.FileNotFound);

        try
        {
            // DOCX/XLSX are themselves ZIP files — save the stream as-is without any extraction.
            await _fileStorage.SaveAsync(attachment.StoragePath, request.FileStream, ct);

            // Update attachment metadata
            attachment.UpdateFileSize(request.FileSize);

            _context.Attachments.Update(attachment);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("[ONLYOFFICE] File updated successfully: {AttachmentId}, size={Size}", 
                request.AttachmentId, request.FileSize);

            // Get updated DTO
            var dto = await _context.ProjectAttachmentDtoAsync(attachment.Id, ct);
            return Result.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ONLYOFFICE] Failed to update file: {AttachmentId}", request.AttachmentId);
            return Result.Failure<AttachmentDto>(Error.FileStorageError);
        }
    }
}
