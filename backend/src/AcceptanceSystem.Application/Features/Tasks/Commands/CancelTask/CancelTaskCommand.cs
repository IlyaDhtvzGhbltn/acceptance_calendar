using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.CancelTask;

public sealed record CancelTaskCommand(Guid TaskId) : IRequest<Result<TaskDto>>;
