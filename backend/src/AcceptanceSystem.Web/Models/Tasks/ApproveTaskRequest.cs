namespace AcceptanceSystem.Web.Models.Tasks;

// При согласовании МП/Админ назначает даты задачи.
public sealed record ApproveTaskRequest(DateOnly PlannedStartDate, DateOnly PlannedEndDate);
