using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Queries.Download;

public sealed record DownloadAttachmentQuery(Guid AttachmentId) : IRequest<Result<FileDownloadResult>>;
