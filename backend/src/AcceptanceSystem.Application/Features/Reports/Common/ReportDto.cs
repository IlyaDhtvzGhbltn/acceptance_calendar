namespace AcceptanceSystem.Application.Features.Reports.Common;

public sealed record ReportDto(
    IReadOnlyDictionary<string, int> ContractsByStatus,
    IReadOnlyDictionary<string, int> ContractsByKind,
    double AvgReworkRounds,
    double AvgTaskDurationDays,
    IReadOnlyDictionary<string, int> CommentsByRole,
    IReadOnlyDictionary<string, int> CommentsByAssignee,
    int OverduePlannedDateCount,
    IReadOnlyList<WeeklyTaskCount> TasksPerWeek,
    // V3.7 — производные метрики процесса v3.
    // ПСИ: число задач, вошедших в стадию (без кругов-допоказов), число допоказов и их доля.
    int PsiTaskCount,
    int PsiReshowCount,
    double PsiTaskSharePercent,
    // Снятые МП как нелегитимные замечания, по ролям.
    IReadOnlyDictionary<string, int> DismissedCommentsByRole,
    // Мелкие замечания: всего, устранено и среднее время до устранения (дни).
    int MinorCommentCount,
    int ResolvedMinorCommentCount,
    double AvgMinorResolutionDays,
    // Дедлайны подзадач. SubTasksWithDeadline — весь охват (с решёнными с опозданием и не
    // наступившими, поэтому ≠ Met+Overdue). DeadlineCompliancePercent = в срок ÷ (в срок +
    // с опозданием + просроченные), по определившимся.
    int SubTasksWithDeadline,
    int SubTasksMetDeadline,
    int SubTasksOverdue,
    double DeadlineCompliancePercent);

public sealed record WeeklyTaskCount(DateOnly WeekStart, int Count);
