using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.UpdateContract;

public sealed record UpdateContractCommand(
    Guid ContractId,
    string Number,
    string? EisLink,
    string SystemName,
    ContractKind Kind) : IRequest<Result<ContractDto>>;
