using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Reports.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Reports.Queries.ExportReport;

public sealed record ExportReportQuery(
    DateOnly? DateFrom = null,
    DateOnly? DateTo = null) : IRequest<Result<ExportReportResult>>;
