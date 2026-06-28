using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.DeleteSubTask;

public sealed record DeleteSubTaskCommand(Guid SubTaskId) : IRequest<Result>;
