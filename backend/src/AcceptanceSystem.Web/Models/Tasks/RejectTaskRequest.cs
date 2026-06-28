namespace AcceptanceSystem.Web.Models.Tasks;

public sealed record RejectTaskRequest(string Comment, IReadOnlyList<Guid>? AttachmentIds = null);
