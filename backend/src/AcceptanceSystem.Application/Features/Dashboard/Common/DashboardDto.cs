using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;

namespace AcceptanceSystem.Application.Features.Dashboard.Common;

public sealed record DashboardDto(
    IReadOnlyList<ContractDto>? MyContracts,
    IReadOnlyList<TaskDto>? UpcomingTasks,
    IReadOnlyList<TaskDto>? OpenComments,
    IReadOnlyList<TaskDto>? ValidationQueue,
    int? ValidationQueueCount,
    IReadOnlyList<TaskDto>? ApprovedAwaitingDistribution,
    IReadOnlyList<DashboardSubTaskDto>? MyPendingSubTasks,
    DashboardStatsDto? Stats,
    // V3.7 — секции процесса v3 (дефолты null: роль заполняет только свои).
    // МП/Админ: «Проверка замечаний» (CommentsReview) и «ПСИ» (стадия ПСИ).
    IReadOnlyList<TaskDto>? CommentsReviewQueue = null,
    int? CommentsReviewQueueCount = null,
    IReadOnlyList<TaskDto>? PsiQueue = null,
    int? PsiQueueCount = null,
    // РП: задачи с незакрытыми мелкими замечаниями.
    IReadOnlyList<TaskDto>? OpenMinorComments = null,
    int? OpenMinorCommentsCount = null,
    // МП/Админ: «Ожидают раздачи» — утверждённые задачи, по которым МП ещё не завершил раздачу подзадач.
    int? ApprovedAwaitingDistributionCount = null,
    // РП: «Отклонённые задачи» — возвращённые МП на переотправку (ValidationRejected, ещё без дат).
    IReadOnlyList<TaskDto>? RejectedTasks = null,
    int? RejectedTasksCount = null);

public sealed record DashboardStatsDto(
    int OpenContracts,
    int ClosedContracts,
    int TasksInProgress,
    int CompletedTasks,
    double AvgReworkRounds);

public sealed record DashboardSubTaskDto(
    Guid Id,
    Guid TaskId,
    string Role,
    string Title,
    string Status,
    string ContractNumber,
    string SystemName,
    string StageName,
    DateTime CreatedAt);
