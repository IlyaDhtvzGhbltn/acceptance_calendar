namespace AcceptanceSystem.Web.Models.Tasks;

public sealed record ResubmitTaskRequest(string Comment, IReadOnlyList<Guid>? AttachmentIds = null);
