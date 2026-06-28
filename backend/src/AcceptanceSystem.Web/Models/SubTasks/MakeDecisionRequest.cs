namespace AcceptanceSystem.Web.Models.SubTasks;

public sealed record MakeDecisionRequest(bool IsApproved, string? Comment, string? Severity);
