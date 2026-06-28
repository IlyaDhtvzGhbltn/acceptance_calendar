using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskChainFiles;

// Лента файлов всей цепочки доработок задачи (по RootTaskId): любой круг видит файлы всех задач.
public sealed record GetTaskChainFilesQuery(Guid TaskId)
    : IRequest<Result<IReadOnlyList<AttachmentDto>>>;
