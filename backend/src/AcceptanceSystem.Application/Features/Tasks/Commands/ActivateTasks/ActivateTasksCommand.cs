using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ActivateTasks;

public sealed record ActivateTasksCommand : IRequest<Result<ActivateTasksResultDto>>;
