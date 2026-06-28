namespace AcceptanceSystem.Application.Features.Contracts.Common;

public sealed record ContractDto(
    Guid Id,
    string Number,
    string? EisLink,
    string SystemName,
    string Kind,
    string Status,
    string OwnerName,
    int StagesCount,
    DateTime CreatedAt);
