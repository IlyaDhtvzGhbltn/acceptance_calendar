namespace AcceptanceSystem.Application.Features.Attachments.Common;

public sealed record FileDownloadResult(Stream Content, string FileName, string ContentType);
