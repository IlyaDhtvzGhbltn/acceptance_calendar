using AcceptanceSystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Common.Services;

// Переиспользуемый хелпер каскада (эталон — DeleteContractCommandHandler): удаление этапа/задачи/вложения
// гасит тех же детей. Помечает сущности удалёнными (Remove → SoftDeleteInterceptor), вызывающий хендлер
// сохраняет всё одним SaveChanges.
internal sealed class CascadeDeleteService(IApplicationDbContext context) : ICascadeDeleteService
{
    public async Task DeleteStageChildrenAsync(IReadOnlyCollection<Guid> stageIds, CancellationToken ct)
    {
        if (stageIds.Count == 0)
            return;

        var tasks = await context.AcceptanceTasks
            .Where(t => stageIds.Contains(t.StageId))
            .ToListAsync(ct);

        await DeleteTaskChildrenAsync(tasks.Select(t => t.Id).ToList(), ct);
        context.AcceptanceTasks.RemoveRange(tasks);

        // Документы этапа (ТЗ/ПН) — тоже дети этапа.
        await RemoveAttachmentsByOwnerAsync(stageIds, ct);
    }

    public async Task DeleteTaskChildrenAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken ct)
    {
        if (taskIds.Count == 0)
            return;

        var subTasks = await context.SubTasks
            .Where(st => taskIds.Contains(st.TaskId))
            .ToListAsync(ct);
        var subTaskIds = subTasks.Select(st => st.Id).ToList();

        await DeleteAttachmentLinksBySubTaskAsync(subTaskIds, ct);
        context.SubTasks.RemoveRange(subTasks);

        await RemoveAttachmentsByOwnerAsync(taskIds.Concat(subTaskIds).ToList(), ct);
    }

    public async Task DeleteAttachmentLinksAsync(IReadOnlyCollection<Guid> attachmentIds, CancellationToken ct)
    {
        if (attachmentIds.Count == 0)
            return;

        var links = await context.SubTaskAttachmentLinks
            .Where(l => attachmentIds.Contains(l.AttachmentId))
            .ToListAsync(ct);

        context.SubTaskAttachmentLinks.RemoveRange(links);
    }

    private async Task DeleteAttachmentLinksBySubTaskAsync(
        IReadOnlyCollection<Guid> subTaskIds, CancellationToken ct)
    {
        if (subTaskIds.Count == 0)
            return;

        var links = await context.SubTaskAttachmentLinks
            .Where(l => subTaskIds.Contains(l.SubTaskId))
            .ToListAsync(ct);

        context.SubTaskAttachmentLinks.RemoveRange(links);
    }

    // OwnerId — собственный Guid сущности-владельца (этап/задача/подзадача), глобально уникальный,
    // поэтому тип владельца в фильтре не нужен (как в исходном каскаде ГК).
    private async Task RemoveAttachmentsByOwnerAsync(IReadOnlyCollection<Guid> ownerIds, CancellationToken ct)
    {
        if (ownerIds.Count == 0)
            return;

        var attachments = await context.Attachments
            .Where(a => ownerIds.Contains(a.OwnerId))
            .ToListAsync(ct);

        context.Attachments.RemoveRange(attachments);
    }
}
