using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Attachments.Queries.GetInfo;

public sealed class GetAttachmentInfoQueryHandler
    : IRequestHandler<GetAttachmentInfoQuery, Result<AttachmentInfoDto>>
{
    private readonly IApplicationDbContext _context;

    public GetAttachmentInfoQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<AttachmentInfoDto>> Handle(
        GetAttachmentInfoQuery request, CancellationToken ct)
    {
        var attachment = await _context.Attachments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);

        if (attachment is null)
            return Result.Failure<AttachmentInfoDto>(Error.FileNotFound);

        return Result.Success(new AttachmentInfoDto(attachment.SizeBytes, attachment.UpdatedAt));
    }
}
