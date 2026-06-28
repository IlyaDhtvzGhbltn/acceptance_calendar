using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTasks.Common;

// Плоский узел для построения истории подзадач в памяти (цепочки по ParentSubTaskId).
internal sealed record SubTaskHistoryNode(
    Guid Id,
    Guid? ParentSubTaskId,
    Guid TaskId,
    string Status,
    string? Comment,
    string? Severity,
    string? DismissalReason,
    string? DecidedByName,
    DateTime? DecidedAt,
    DateTime CreatedAt)
{
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = Array.Empty<AttachmentDto>();
}

internal static class SubTaskQueryExtensions
{
    internal static async Task<SubTaskDto> ProjectSubTaskDtoAsync(
        this IApplicationDbContext context, Guid subTaskId, CancellationToken ct) =>
        await context.SubTasks.AsNoTracking()
            .Where(st => st.Id == subTaskId)
            .Select(st => new SubTaskDto(
                st.Id, st.TaskId,
                st.Role.ToString(), st.AssigneeId, st.Assignee.FullName,
                st.Title, st.Status.ToString(), st.Comment,
                st.DecidedBy != null ? st.DecidedBy.FullName : null,
                st.DecidedAt, st.CreatedAt,
                st.ParentSubTaskId,
                st.ParentSubTask != null ? st.ParentSubTask.Comment : null,
                st.Severity != null ? st.Severity.ToString() : null,
                st.DismissalReason,
                st.RemediationState != null ? st.RemediationState.ToString() : null,
                st.RemediationResponse,
                st.RemediationDecidedBy != null ? st.RemediationDecidedBy.FullName : null,
                st.RemediationDecidedAt,
                st.StartDate, st.Deadline))
            .FirstAsync(ct);

    internal static async Task<List<SubTaskDto>> ProjectSubTaskDtosForTaskAsync(
        this IApplicationDbContext context, Guid taskId, CancellationToken ct) =>
        await context.SubTasks.AsNoTracking()
            .Where(st => st.TaskId == taskId)
            .ProjectSubTaskDtos(context)
            .ToListAsync(ct);

    // Канонический список подзадач: хронологический порядок + раздача файлов задачи (M2M). Проекция
    // над уже отфильтрованным запросом — ветки чтения отличаются только Where (assignee vs all), фильтр
    // за вызывающим. Attachments — коррелированный подзапрос по SubTaskAttachmentLinks (у SubTask нет
    // навигации к связям, потому DbContext параметром); проекция связи — общая LinkedAttachmentProjection.
    internal static IQueryable<SubTaskDto> ProjectSubTaskDtos(
        this IQueryable<SubTask> query, IApplicationDbContext context) =>
        query
            .OrderBy(st => st.CreatedAt)
            .Select(st => new SubTaskDto(
                st.Id, st.TaskId,
                st.Role.ToString(), st.AssigneeId, st.Assignee.FullName,
                st.Title, st.Status.ToString(), st.Comment,
                st.DecidedBy != null ? st.DecidedBy.FullName : null,
                st.DecidedAt, st.CreatedAt,
                st.ParentSubTaskId,
                st.ParentSubTask != null ? st.ParentSubTask.Comment : null,
                st.Severity != null ? st.Severity.ToString() : null,
                st.DismissalReason,
                st.RemediationState != null ? st.RemediationState.ToString() : null,
                st.RemediationResponse,
                st.RemediationDecidedBy != null ? st.RemediationDecidedBy.FullName : null,
                st.RemediationDecidedAt,
                st.StartDate, st.Deadline)
            {
                Attachments = context.SubTaskAttachmentLinks
                    .Where(l => l.SubTaskId == st.Id)
                    .Select(AttachmentQueryExtensions.LinkedAttachmentProjection)
                    .ToList()
            });

    // Для каждого узла — список его предков по ParentSubTaskId (от самого раннего круга к недавнему),
    // с меткой круга задачи-предка. Чистая функция: вход — плоские узлы цепочки + метки по TaskId.
    internal static IReadOnlyDictionary<Guid, IReadOnlyList<SubTaskHistoryEntryDto>> BuildHistoryChains(
        IReadOnlyList<SubTaskHistoryNode> nodes,
        IReadOnlyDictionary<Guid, string> reworkLabelByTaskId)
    {
        var byId = nodes.ToDictionary(n => n.Id);
        var result = new Dictionary<Guid, IReadOnlyList<SubTaskHistoryEntryDto>>();

        foreach (var node in nodes)
        {
            var ancestors = new List<SubTaskHistoryEntryDto>();
            var parentId = node.ParentSubTaskId;
            while (parentId is { } id && byId.TryGetValue(id, out var parent))
            {
                reworkLabelByTaskId.TryGetValue(parent.TaskId, out var label);
                ancestors.Add(new SubTaskHistoryEntryDto(
                    parent.Id, label, parent.Status, parent.Comment, parent.Severity,
                    parent.DismissalReason, parent.DecidedByName, parent.DecidedAt, parent.CreatedAt)
                {
                    Attachments = parent.Attachments
                });
                parentId = parent.ParentSubTaskId;
            }

            if (ancestors.Count > 0)
            {
                ancestors.Reverse(); // от самого раннего круга к недавнему
                result[node.Id] = ancestors;
            }
        }

        return result;
    }
}
