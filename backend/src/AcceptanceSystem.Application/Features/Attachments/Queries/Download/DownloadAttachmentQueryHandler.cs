using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Attachments.Queries.Download;

public sealed class DownloadAttachmentQueryHandler
    : IRequestHandler<DownloadAttachmentQuery, Result<FileDownloadResult>>
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    private readonly IApplicationDbContext _context;
    private readonly IAttachmentAccessResolver _accessResolver;
    private readonly IFileStorage _fileStorage;

    public DownloadAttachmentQueryHandler(
        IApplicationDbContext context,
        IAttachmentAccessResolver accessResolver,
        IFileStorage fileStorage)
    {
        _context = context;
        _accessResolver = accessResolver;
        _fileStorage = fileStorage;
    }

    public async Task<Result<FileDownloadResult>> Handle(
        DownloadAttachmentQuery request, CancellationToken ct)
    {
        var attachment = await _context.Attachments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);

        if (attachment is null)
            return Result.Failure<FileDownloadResult>(Error.FileNotFound);

        var access = await _accessResolver.CheckDownloadAccessAsync(attachment, ct);
        if (access.IsFailure)
            return Result.Failure<FileDownloadResult>(access.Error);

        Stream stream;
        try
        {
            stream = await _fileStorage.OpenReadAsync(attachment.StoragePath, ct);
        }
        catch (FileNotFoundException)
        {
            // Запись есть в БД, но файла нет на диске (расхождение БД/хранилища).
            return Result.Failure<FileDownloadResult>(Error.FileNotFound);
        }

        var extension = Path.GetExtension(attachment.OriginalName);
        var contentType = ContentTypes.GetValueOrDefault(extension, "application/octet-stream");

        return Result.Success(new FileDownloadResult(stream, attachment.OriginalName, contentType));
    }
}
