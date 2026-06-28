using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.RejectTask;

public sealed record RejectTaskCommand(
    Guid TaskId,
    string Comment,
    IReadOnlyList<Guid>? AttachmentIds = null) : IRequest<Result<TaskDto>>;
