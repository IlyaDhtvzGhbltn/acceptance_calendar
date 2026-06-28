using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Stages.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Stages.Commands.UpdateStage;

public sealed record UpdateStageCommand(
    Guid StageId,
    string Name,
    DateOnly? PlannedDate) : IRequest<Result<StageDto>>;
