using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetContractInfoByTask;

public sealed record GetContractInfoByTaskQuery(Guid TaskId)
    : IRequest<Result<ContractDto>>;
