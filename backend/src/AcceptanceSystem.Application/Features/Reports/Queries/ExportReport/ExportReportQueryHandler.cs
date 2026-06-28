using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Reports.Common;
using AcceptanceSystem.Application.Features.Reports.Queries.GetReport;
using MediatR;

namespace AcceptanceSystem.Application.Features.Reports.Queries.ExportReport;

public sealed class ExportReportQueryHandler
    : IRequestHandler<ExportReportQuery, Result<ExportReportResult>>
{
    private readonly ISender _sender;
    private readonly IExcelExportService _excelExport;

    public ExportReportQueryHandler(
        ISender sender,
        IExcelExportService excelExport)
    {
        _sender = sender;
        _excelExport = excelExport;
    }

    public async Task<Result<ExportReportResult>> Handle(
        ExportReportQuery request, CancellationToken cancellationToken)
    {
        // Доступ проверяют политика контроллера и handler GetReportQuery.
        var reportResult = await _sender.Send(
            new GetReportQuery(request.DateFrom, request.DateTo),
            cancellationToken);

        if (reportResult.IsFailure)
            return Result.Failure<ExportReportResult>(reportResult.Error);

        var content = _excelExport.GenerateReport(
            reportResult.Value, request.DateFrom, request.DateTo);

        var fileName = BuildFileName(request.DateFrom, request.DateTo);

        return Result.Success(new ExportReportResult(
            content,
            fileName,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
    }

    private static string BuildFileName(DateOnly? from, DateOnly? to)
    {
        if (from.HasValue && to.HasValue)
            return $"report_{from.Value:yyyy-MM-dd}_{to.Value:yyyy-MM-dd}.xlsx";

        if (from.HasValue)
            return $"report_from_{from.Value:yyyy-MM-dd}.xlsx";

        if (to.HasValue)
            return $"report_to_{to.Value:yyyy-MM-dd}.xlsx";

        return "report.xlsx";
    }
}
