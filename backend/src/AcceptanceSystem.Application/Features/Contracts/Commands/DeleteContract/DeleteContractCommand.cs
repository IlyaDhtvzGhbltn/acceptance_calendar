using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.DeleteContract;

public sealed record DeleteContractCommand(Guid ContractId) : IRequest<Result>;
