using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Upload;

public sealed class UploadAttachmentCommandHandler
    : IRequestHandler<UploadAttachmentCommand, Result<AttachmentDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorage _fileStorage;
    private readonly IAttachmentAccessResolver _accessResolver;
    private readonly ILogger<UploadAttachmentCommandHandler> _logger;

    public UploadAttachmentCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IFileStorage fileStorage,
        IAttachmentAccessResolver accessResolver,
        ILogger<UploadAttachmentCommandHandler> logger)
    {
        _context = context;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
        _accessResolver = accessResolver;
        _logger = logger;
    }

    public async Task<Result<AttachmentDto>> Handle(
        UploadAttachmentCommand request, CancellationToken ct)
    {
        var access = await _accessResolver.CheckUploadAccessAsync(request.OwnerType, request.OwnerId, ct);
        if (access.IsFailure)
            return Result.Failure<AttachmentDto>(access.Error);

        // Kind обязателен для документа этапа и запрещён для свободных вложений (дублирует Validator).
        if ((request.OwnerType == AttachmentOwnerType.Stage) != request.Kind.HasValue)
            return Result.Failure<AttachmentDto>(Error.FileInvalidKind);

        // Тип документа валидируем ДО записи блоба: отказ после SaveAsync оставил бы осиротевший
        // файл (DeleteAttachment чистит вложение мягко, физический файл не трогает).
        if (request.DocumentTypeId is { } documentTypeId)
        {
            if (request.OwnerType != AttachmentOwnerType.Task)
                return Result.Failure<AttachmentDto>(Error.AttachmentNotTaskDocument);

            if (!await _context.DocumentTypes.AnyAsync(d => d.Id == documentTypeId, ct))
                return Result.Failure<AttachmentDto>(Error.DocumentTypeNotFound);
        }

        var sanitizedName = Path.GetFileName(request.FileName);
        var fileKey = Guid.NewGuid();
        var storagePath = $"{request.OwnerType}/{request.OwnerId}/{fileKey}_{sanitizedName}";

        try
        {
            await _fileStorage.SaveAsync(storagePath, request.FileStream, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save file to storage: {StoragePath}", storagePath);
            return Result.Failure<AttachmentDto>(Error.FileStorageError);
        }

        Attachment attachment;
        if (request.OwnerType == AttachmentOwnerType.Stage)
        {
            var nextVersion = await _context.Attachments
                .Where(a => a.OwnerType == AttachmentOwnerType.Stage
                            && a.OwnerId == request.OwnerId
                            && a.Kind == request.Kind)
                .MaxAsync(a => (int?)a.Version, ct) ?? 0;
            nextVersion++;

            attachment = Attachment.CreateStageDocument(
                request.OwnerId, request.Kind!.Value, nextVersion,
                sanitizedName, storagePath, request.FileSize, _currentUser.UserId);
        }
        else
        {
            attachment = Attachment.CreateFreeAttachment(
                request.OwnerType, request.OwnerId,
                sanitizedName, storagePath, request.FileSize, _currentUser.UserId);
        }

        // РП/МП типизирует документ задачи при загрузке (МП также переназначает через PATCH); тип и
        // владелец уже проверены до записи блоба. Вкладка «Файлы» группирует версии по этому типу.
        if (request.DocumentTypeId is { } typeId)
            attachment.SetDocumentType(typeId);

        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync(ct);

        var dto = await _context.ProjectAttachmentDtoAsync(attachment.Id, ct);
        return Result.Success(dto);
    }
}
