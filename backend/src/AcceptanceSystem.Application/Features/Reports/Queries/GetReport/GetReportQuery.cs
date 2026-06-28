using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Reports.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Reports.Queries.GetReport;

public sealed record GetReportQuery(
    DateOnly? DateFrom = null,
    DateOnly? DateTo = null) : IRequest<Result<ReportDto>>;
