namespace AcceptanceSystem.Web.Models.Stages;

public sealed record CreateStageRequest(Guid ContractId, string Name, DateOnly? PlannedDate);
