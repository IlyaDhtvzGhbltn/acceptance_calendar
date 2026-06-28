namespace AcceptanceSystem.Application.Features.Reports.Common;

public sealed record ExportReportResult(byte[] Content, string FileName, string ContentType);
