using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ResubmitTask;

public sealed record ResubmitTaskCommand(
    Guid TaskId,
    string Comment,
    IReadOnlyList<Guid>? AttachmentIds = null) : IRequest<Result<TaskDto>>;
