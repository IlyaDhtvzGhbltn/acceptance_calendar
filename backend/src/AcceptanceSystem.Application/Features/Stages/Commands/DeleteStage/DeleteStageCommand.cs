using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Stages.Commands.DeleteStage;

public sealed record DeleteStageCommand(Guid StageId) : IRequest<Result>;
