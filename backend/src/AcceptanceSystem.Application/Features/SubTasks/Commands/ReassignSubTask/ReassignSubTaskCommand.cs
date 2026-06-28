using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ReassignSubTask;

public sealed record ReassignSubTaskCommand(
    Guid SubTaskId,
    Guid NewAssigneeId) : IRequest<Result<SubTaskDto>>;
