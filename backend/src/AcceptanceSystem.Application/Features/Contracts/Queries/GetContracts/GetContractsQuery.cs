using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContracts;

public sealed record GetContractsQuery(
    ContractStatus? Status = null,
    ContractKind? Kind = null,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<ContractDto>>>;
