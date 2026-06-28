using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.SubTasks;

public sealed record AddSubTaskRequest(SubTaskRole Role, Guid AssigneeId, string Title, DateOnly? StartDate = null, DateOnly? Deadline = null);
