using AcceptanceSystem.Application.Features.Attachments.Common;

namespace AcceptanceSystem.Application.Features.SubTasks.Common;

// Предыдущая итерация подзадачи в цепочке доработок (предок по ParentSubTaskId): что было
// в прошлом круге — замечание, его критичность/снятие, решение и приложенные файлы.
// ReworkLabel — круг задачи-предка («Исходная приёмка»/«Доработка N»).
public sealed record SubTaskHistoryEntryDto(
    Guid SubTaskId,
    string? ReworkLabel,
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
