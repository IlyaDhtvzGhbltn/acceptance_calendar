using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Stages.Queries.GetStageById;

public sealed record GetStageByIdQuery(Guid StageId) : IRequest<Result<StageDetailDto>>;
