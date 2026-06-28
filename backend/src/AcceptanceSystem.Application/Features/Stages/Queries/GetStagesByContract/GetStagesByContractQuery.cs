using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Stages.Queries.GetStagesByContract;

public sealed record GetStagesByContractQuery(Guid ContractId)
    : IRequest<Result<IReadOnlyList<StageDto>>>;
