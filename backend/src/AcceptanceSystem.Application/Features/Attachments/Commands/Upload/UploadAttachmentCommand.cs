using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Upload;

public sealed record UploadAttachmentCommand(
    AttachmentOwnerType OwnerType,
    Guid OwnerId,
    FileKind? Kind,
    string FileName,
    long FileSize,
    Stream FileStream,
    Guid? DocumentTypeId = null) : IRequest<Result<AttachmentDto>>;
