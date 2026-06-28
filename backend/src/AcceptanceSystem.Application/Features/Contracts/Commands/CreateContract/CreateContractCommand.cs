using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.CreateContract;

public sealed record CreateContractCommand(
    string Number,
    string? EisLink,
    string SystemName,
    ContractKind Kind,
    IReadOnlyList<CreateContractStageItem> Stages) : IRequest<Result<ContractDto>>;
