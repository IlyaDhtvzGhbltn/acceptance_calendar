using AcceptanceSystem.Application.Features.Attachments.Common;

namespace AcceptanceSystem.Application.Features.SubTasks.Common;

public sealed record SubTaskDto(
    Guid Id,
    Guid TaskId,
    string Role,
    Guid AssigneeId,
    string AssigneeName,
    string Title,
    string Status,
    string? Comment,
    string? DecidedByName,
    DateTime? DecidedAt,
    DateTime CreatedAt,
    Guid? ParentSubTaskId,
    string? PreviousComment,
    string? Severity,
    string? DismissalReason,
    string? RemediationState,
    string? RemediationResponse,
    // Решение МП/Админа по устранению мелкого замечания (приёмка/отклонение): кто и когда.
    string? RemediationDecidedByName,
    DateTime? RemediationDecidedAt,
    // Период планового выполнения (ставит МП): начало и конец/крайний срок; null — не задан.
    DateOnly? StartDate,
    DateOnly? Deadline)
{
    // Файлы задачи, привязанные к подзадаче (M2M). По умолчанию пусто — заполняется
    // там, где раздача файлов значима (список подзадач задачи).
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = Array.Empty<AttachmentDto>();

    // Предыдущие итерации этой подзадачи в цепочке доработок (предки по ParentSubTaskId).
    // Заполняется для исполнителя — чтобы в новом круге он видел свои прошлые проверки.
    public IReadOnlyList<SubTaskHistoryEntryDto> History { get; init; } = Array.Empty<SubTaskHistoryEntryDto>();
}
