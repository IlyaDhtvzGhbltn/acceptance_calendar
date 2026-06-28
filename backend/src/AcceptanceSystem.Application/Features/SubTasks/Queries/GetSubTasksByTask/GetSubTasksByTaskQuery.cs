using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Queries.GetSubTasksByTask;

public sealed record GetSubTasksByTaskQuery(Guid TaskId)
    : IRequest<Result<IReadOnlyList<SubTaskDto>>>;
