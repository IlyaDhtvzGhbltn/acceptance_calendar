using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskChainFiles;

public sealed class GetTaskChainFilesQueryHandler
    : IRequestHandler<GetTaskChainFilesQuery, Result<IReadOnlyList<AttachmentDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IAttachmentAccessResolver _accessResolver;

    public GetTaskChainFilesQueryHandler(
        IApplicationDbContext context,
        IAttachmentAccessResolver accessResolver)
    {
        _context = context;
        _accessResolver = accessResolver;
    }

    public async Task<Result<IReadOnlyList<AttachmentDto>>> Handle(
        GetTaskChainFilesQuery request, CancellationToken ct)
    {
        // Доступ проверяем к запрошенной задаче; файлы остальных кругов цепочки прозрачны для
        // ролей карточки (та же модель видимости, что у вкладки «Файлы» одной задачи).
        var access = await _accessResolver.CheckReadAccessAsync(
            AttachmentOwnerType.Task, request.TaskId, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<AttachmentDto>>(access.Error);

        var files = await _context.ProjectTaskChainFilesAsync(request.TaskId, ct);
        return Result.Success(files);
    }
}
