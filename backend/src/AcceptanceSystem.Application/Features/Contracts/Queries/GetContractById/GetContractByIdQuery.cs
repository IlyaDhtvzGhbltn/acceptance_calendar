using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContractById;

public sealed record GetContractByIdQuery(Guid ContractId) : IRequest<Result<ContractDetailDto>>;
