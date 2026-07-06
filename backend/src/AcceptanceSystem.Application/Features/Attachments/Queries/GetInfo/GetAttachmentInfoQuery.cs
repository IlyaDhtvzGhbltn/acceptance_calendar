using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Queries.GetInfo;

public sealed record AttachmentInfoDto(long SizeBytes, DateTime? UpdatedAt);

public sealed record GetAttachmentInfoQuery(Guid AttachmentId) : IRequest<Result<AttachmentInfoDto>>;
