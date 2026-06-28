namespace AcceptanceSystem.Web.Models.SubTasks;

public sealed record MakePsiDecisionRequest(
    bool IsApproved,
    string? Comment,
    string? Severity,
    string? RecordLink);
