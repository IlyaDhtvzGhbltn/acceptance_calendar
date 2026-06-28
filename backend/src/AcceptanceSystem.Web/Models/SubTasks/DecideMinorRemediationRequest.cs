namespace AcceptanceSystem.Web.Models.SubTasks;

public sealed record DecideMinorRemediationRequest(
    bool IsAccepted,
    string? RejectionReason,
    List<Guid>? AttachmentIds);
