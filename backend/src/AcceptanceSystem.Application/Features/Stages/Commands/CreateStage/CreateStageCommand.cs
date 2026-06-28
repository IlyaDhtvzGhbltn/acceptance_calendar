using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Stages.Commands.CreateStage;

public sealed record CreateStageCommand(
    Guid ContractId,
    string Name,
    DateOnly? PlannedDate) : IRequest<Result<StageDto>>;
