using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Queries.GetByOwner;

public sealed record GetAttachmentsByOwnerQuery(AttachmentOwnerType OwnerType, Guid OwnerId)
    : IRequest<Result<IReadOnlyList<AttachmentDto>>>;
