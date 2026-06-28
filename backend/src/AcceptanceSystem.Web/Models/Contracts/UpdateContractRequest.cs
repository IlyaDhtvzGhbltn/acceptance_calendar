using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.Contracts;

public sealed record UpdateContractRequest(string Number, string? EisLink, string SystemName, ContractKind Kind);
