using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Delete;

public sealed record DeleteAttachmentCommand(Guid AttachmentId) : IRequest<Result>;
