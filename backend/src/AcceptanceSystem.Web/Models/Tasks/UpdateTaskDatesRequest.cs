namespace AcceptanceSystem.Web.Models.Tasks;

public sealed record UpdateTaskDatesRequest(DateOnly NewStartDate, DateOnly NewEndDate);
