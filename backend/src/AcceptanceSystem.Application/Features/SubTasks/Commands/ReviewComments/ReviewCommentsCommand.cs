using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ReviewComments;

// Проверка легитимности замечаний МП: по каждому замечанию — подтвердить (IsLegitimate)
// или снять (нелегитимное; DismissalReason обязателен). Возвращает обновлённую задачу.
public sealed record ReviewCommentsCommand(
    Guid TaskId,
    IReadOnlyList<CommentVerdict> Verdicts) : IRequest<Result<TaskDto>>;

public sealed record CommentVerdict(Guid SubTaskId, bool IsLegitimate, string? DismissalReason);
