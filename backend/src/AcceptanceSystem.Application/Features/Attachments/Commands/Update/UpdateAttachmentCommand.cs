using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Update;

public sealed record UpdateAttachmentCommand(
    Guid AttachmentId,
    Stream FileStream,
    long FileSize) : IRequest<Result<AttachmentDto>>;
