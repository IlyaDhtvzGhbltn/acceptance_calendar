using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Features.Reports.Common;
using ClosedXML.Excel;
using ClosedXML.Graphics;

namespace AcceptanceSystem.Infrastructure.Excel;

public sealed class ClosedXmlExcelExportService : IExcelExportService
{
    static ClosedXmlExcelExportService()
    {
        // Грузим Calibri напрямую, чтобы не сканировать C:\Windows\Fonts\ (битая запись Mysql даёт UnauthorizedAccessException).
        var calibriPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "calibri.ttf");
        if (File.Exists(calibriPath))
        {
            using var fs = File.OpenRead(calibriPath);
            LoadOptions.DefaultGraphicEngine = DefaultGraphicEngine.CreateOnlyWithFonts(fs);
        }
    }

    private static readonly Dictionary<string, string> StatusLabels = new()
    {
        ["Open"] = "Открытые",
        ["Closed"] = "Закрытые",
    };

    private static readonly Dictionary<string, string> KindLabels = new()
    {
        ["Modernization"] = "Модернизация",
        ["Maintenance"] = "Сопровождение",
        ["MaintenanceAdaptive"] = "Адаптационное сопровождение",
    };

    private static readonly Dictionary<string, string> RoleLabels = new()
    {
        ["SRE"] = "SRE",
        ["Analyst"] = "Аналитик",
        ["ReleaseManager"] = "Релиз-менеджер",
        ["MP"] = "Менеджер приёмки",
    };

    public byte[] GenerateReport(ReportDto report, DateOnly? dateFrom, DateOnly? dateTo)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Отчёт");

        var row = 1;

        ws.Cell(row, 1).Value = "Отчёт по приёмкам";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        var periodText = BuildPeriodText(dateFrom, dateTo);
        ws.Cell(row, 1).Value = periodText;
        ws.Cell(row, 1).Style.Font.Italic = true;
        row += 2;

        row = WriteSection(ws, row, "Контракты по статусу", report.ContractsByStatus, StatusLabels);
        row++;
        row = WriteSection(ws, row, "Контракты по типу", report.ContractsByKind, KindLabels);
        row++;

        ws.Cell(row, 1).Value = "Среднее число доработок";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = report.AvgReworkRounds;
        row++;

        ws.Cell(row, 1).Value = "Средняя длительность задачи (дни)";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = report.AvgTaskDurationDays;
        row += 2;

        row = WriteSection(ws, row, "Замечания по ролям", report.CommentsByRole, RoleLabels);
        row++;

        row = WriteSection(ws, row, "Замечания по исполнителям", report.CommentsByAssignee, new Dictionary<string, string>());
        row++;

        ws.Cell(row, 1).Value = "Просроченные этапы";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = report.OverduePlannedDateCount;
        row += 2;

        // ПСИ
        row = WriteMetric(ws, row, "Задачи с ПСИ", report.PsiTaskCount);
        row = WriteMetric(ws, row, "Число допоказов ПСИ", report.PsiReshowCount);
        row = WriteMetric(ws, row, "Доля задач с ПСИ, %", report.PsiTaskSharePercent);
        row++;

        row = WriteSection(ws, row, "Снятые замечания (нелегитимные) по ролям",
            report.DismissedCommentsByRole, RoleLabels);
        row++;

        // Мелкие замечания
        row = WriteMetric(ws, row, "Мелкие замечания (всего)", report.MinorCommentCount);
        row = WriteMetric(ws, row, "Мелкие замечания (устранено)", report.ResolvedMinorCommentCount);
        row = WriteMetric(ws, row, "Среднее время устранения, дни", report.AvgMinorResolutionDays);
        row++;

        // Дедлайны подзадач
        row = WriteMetric(ws, row, "Подзадачи с дедлайном", report.SubTasksWithDeadline);
        row = WriteMetric(ws, row, "Решено в срок", report.SubTasksMetDeadline);
        row = WriteMetric(ws, row, "Просрочено", report.SubTasksOverdue);
        row = WriteMetric(ws, row, "Соблюдение дедлайнов, %", report.DeadlineCompliancePercent);
        row += 2;

        row = WriteWeeklyTable(ws, row, report.TasksPerWeek);

        ws.Column(1).Width = 35;
        ws.Column(2).Width = 20;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static int WriteMetric(IXLWorksheet ws, int row, string label, XLCellValue value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
        return row + 1;
    }

    private static int WriteSection(
        IXLWorksheet ws,
        int row,
        string title,
        IReadOnlyDictionary<string, int> data,
        Dictionary<string, string> labels)
    {
        ws.Cell(row, 1).Value = title;
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        foreach (var (key, count) in data)
        {
            ws.Cell(row, 1).Value = labels.GetValueOrDefault(key, key);
            ws.Cell(row, 2).Value = count;
            row++;
        }

        return row;
    }

    private static int WriteWeeklyTable(
        IXLWorksheet ws,
        int row,
        IReadOnlyList<WeeklyTaskCount> tasksPerWeek)
    {
        ws.Cell(row, 1).Value = "Загрузка по неделям";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 12;
        row++;

        ws.Cell(row, 1).Value = "Неделя";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = "Количество задач";
        ws.Cell(row, 2).Style.Font.Bold = true;
        row++;

        foreach (var item in tasksPerWeek)
        {
            ws.Cell(row, 1).Value = item.WeekStart.ToString("dd.MM.yyyy");
            ws.Cell(row, 2).Value = item.Count;
            row++;
        }

        return row;
    }

    private static string BuildPeriodText(DateOnly? from, DateOnly? to)
    {
        if (from.HasValue && to.HasValue)
            return $"Период: {from.Value:dd.MM.yyyy} — {to.Value:dd.MM.yyyy}";

        if (from.HasValue)
            return $"С {from.Value:dd.MM.yyyy}";

        if (to.HasValue)
            return $"По {to.Value:dd.MM.yyyy}";

        return "За весь период";
    }
}
