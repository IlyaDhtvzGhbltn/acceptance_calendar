namespace AcceptanceSystem.Web.Models.Tasks;

public sealed record ReviewCommentsRequest(IReadOnlyList<CommentVerdictRequest>? Verdicts);

public sealed record CommentVerdictRequest(Guid SubTaskId, bool IsLegitimate, string? DismissalReason);
