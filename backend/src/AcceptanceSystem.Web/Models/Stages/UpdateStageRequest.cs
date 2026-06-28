namespace AcceptanceSystem.Web.Models.Stages;

public sealed record UpdateStageRequest(string Name, DateOnly? PlannedDate);
