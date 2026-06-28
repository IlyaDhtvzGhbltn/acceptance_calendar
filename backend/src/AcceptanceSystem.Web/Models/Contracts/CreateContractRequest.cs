using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.Contracts;

public sealed record CreateContractRequest(
    string Number,
    string? EisLink,
    string SystemName,
    ContractKind Kind,
    IReadOnlyList<CreateContractStageItemRequest> Stages);

public sealed record CreateContractStageItemRequest(string Name, DateOnly? PlannedDate);
