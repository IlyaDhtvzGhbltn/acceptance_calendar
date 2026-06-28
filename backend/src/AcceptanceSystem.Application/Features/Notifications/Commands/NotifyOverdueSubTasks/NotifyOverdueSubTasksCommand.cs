using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Notifications.Commands.NotifyOverdueSubTasks;

public sealed record NotifyOverdueSubTasksCommand : IRequest<Result<NotifyOverdueSubTasksResult>>;

public sealed record NotifyOverdueSubTasksResult(int NotifiedCount);
