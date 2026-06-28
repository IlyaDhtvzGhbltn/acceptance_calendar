using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.SubTasks;

public sealed record SaveSubTaskAssignmentsRequest(
    IReadOnlyList<SubTaskAssignmentDraftRequest>? SubTasks);

// Id == null — новая подзадача. AttachmentIds — полный желаемый набор файлов для подзадачи.
public sealed record SubTaskAssignmentDraftRequest(
    Guid? Id,
    SubTaskRole Role,
    Guid AssigneeId,
    string Title,
    DateOnly? StartDate,
    DateOnly? Deadline,
    IReadOnlyList<Guid>? AttachmentIds);
