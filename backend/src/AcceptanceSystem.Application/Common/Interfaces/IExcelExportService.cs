using AcceptanceSystem.Application.Features.Reports.Common;

namespace AcceptanceSystem.Application.Common.Interfaces;

public interface IExcelExportService
{
    byte[] GenerateReport(ReportDto report, DateOnly? dateFrom, DateOnly? dateTo);
}
