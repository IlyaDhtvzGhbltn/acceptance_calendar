using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.DeleteTask;

public sealed record DeleteTaskCommand(Guid TaskId) : IRequest<Result>;
