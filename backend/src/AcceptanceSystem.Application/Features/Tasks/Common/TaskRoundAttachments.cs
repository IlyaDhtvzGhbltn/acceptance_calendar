using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Tasks.Common;

internal static class TaskRoundAttachments
{
    // Привязывает свободные файлы владельца (задачи или подзадачи) к событию-кругу (reject/resubmit
    // задачи, отклонение устранения подзадачи), чтобы они показывались рядом с кругом в треде и истории.
    // false — если хотя бы один переданный id не является файлом этого владельца (чужой/несуществующий).
    internal static async Task<bool> TryLinkToEntryAsync(
        IApplicationDbContext context,
        IReadOnlyList<Guid>? attachmentIds,
        AttachmentOwnerType ownerType,
        Guid ownerId,
        Guid eventId,
        CancellationToken ct)
    {
        if (attachmentIds is null || attachmentIds.Count == 0)
            return true;

        var ids = attachmentIds.Distinct().ToList();

        var attachments = await context.Attachments
            .Where(a => ids.Contains(a.Id)
                     && a.OwnerType == ownerType
                     && a.OwnerId == ownerId)
            .ToListAsync(ct);

        if (attachments.Count != ids.Count)
            return false;

        foreach (var attachment in attachments)
            attachment.LinkToEvent(eventId);

        return true;
    }
}
