using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasksByStage;

public sealed record GetTasksByStageQuery(Guid StageId)
    : IRequest<Result<IReadOnlyList<TaskDto>>>;
