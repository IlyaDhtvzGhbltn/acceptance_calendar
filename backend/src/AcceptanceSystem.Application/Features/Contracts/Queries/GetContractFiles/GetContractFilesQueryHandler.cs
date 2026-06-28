using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContractFiles;

public sealed class GetContractFilesQueryHandler
    : IRequestHandler<GetContractFilesQuery, Result<ContractFilesTreeDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetContractFilesQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<ContractFilesTreeDto>> Handle(
        GetContractFilesQuery request, CancellationToken ct)
    {
        var access = await CheckContractAccessAsync(request.ContractId, ct);
        if (access.IsFailure)
            return Result.Failure<ContractFilesTreeDto>(access.Error);

        var stages = await _context.Stages.AsNoTracking()
            .Where(s => s.ContractId == request.ContractId)
            .OrderBy(s => s.OrderNumber)
            .Select(s => new { s.Id, s.OrderNumber, s.Name })
            .ToListAsync(ct);

        if (stages.Count == 0)
            return Result.Success(new ContractFilesTreeDto(
                request.ContractId, Array.Empty<StageFilesNodeDto>()));

        var stageIds = stages.Select(s => s.Id).ToList();

        // Задачи цепочек (без отменённых), упорядочены по CreatedAt — отсюда позиция «Доработка N».
        var tasks = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => stageIds.Contains(t.StageId) && t.Status != TaskStatus.Cancelled)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new { t.Id, t.StageId, t.RootTaskId, Status = t.Status.ToString() })
            .ToListAsync(ct);

        var taskIds = tasks.Select(t => t.Id).ToList();

        var subTasks = await _context.SubTasks.AsNoTracking()
            .Where(st => taskIds.Contains(st.TaskId))
            .OrderBy(st => st.CreatedAt)
            .Select(st => new
            {
                st.Id,
                st.TaskId,
                Role = st.Role.ToString(),
                AssigneeName = st.Assignee.FullName
            })
            .ToListAsync(ct);

        var subTaskIds = subTasks.Select(st => st.Id).ToList();

        // Все вложения ГК — батч-запросами по уровням владельца (анти-N+1).
        var stageFilesByOwner = await LoadBasicFilesAsync(AttachmentOwnerType.Stage, stageIds, ct);
        var subTaskFilesByOwner = await LoadBasicFilesAsync(AttachmentOwnerType.SubTask, subTaskIds, ct);

        var taskFileRowsByTask = (await _context.Attachments.AsNoTracking()
                .Where(a => a.OwnerType == AttachmentOwnerType.Task && taskIds.Contains(a.OwnerId))
                .Select(a => new TaskFileRow(
                    a.Id, a.OwnerId, a.OriginalName, a.SizeBytes, a.CreatedAt,
                    a.EventId, a.DocumentTypeId,
                    a.UploadedBy.FullName, a.UploadedBy.Role,
                    a.DocumentType != null ? a.DocumentType.Name : null))
                .ToListAsync(ct))
            .GroupBy(r => r.OwnerId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<TaskFileRow>)g.ToList());

        var eventsByTask = (await _context.Events.AsNoTracking()
                .Where(r => r.TargetType == EventTarget.Task && taskIds.Contains(r.TaskId!.Value))
                .ToListAsync(ct))
            .GroupBy(r => r.TaskId!.Value)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<AcceptanceEvent>)g.ToList());

        // Позиция задачи в своей цепочке (по RootTaskId): 0 — исходная, 1+ — доработки.
        var reworkNumberByTask = new Dictionary<Guid, int>();
        foreach (var chain in tasks.GroupBy(t => t.RootTaskId))
        {
            var index = 0;
            foreach (var t in chain)
                reworkNumberByTask[t.Id] = index++;
        }

        var subTasksByTask = subTasks
            .GroupBy(s => s.TaskId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var stageNodes = new List<StageFilesNodeDto>(stages.Count);
        foreach (var stage in stages)
        {
            var chains = tasks
                .Where(t => t.StageId == stage.Id)
                .GroupBy(t => t.RootTaskId)
                .Select(chain => new TaskChainNodeDto(
                    chain.Key,
                    chain.Select(t =>
                    {
                        var rows = taskFileRowsByTask.GetValueOrDefault(t.Id, Array.Empty<TaskFileRow>());
                        var roundMap = TaskRoundResolver.Resolve(
                            eventsByTask.GetValueOrDefault(t.Id, Array.Empty<AcceptanceEvent>()));
                        var taskFiles = AttachmentQueryExtensions.ComputeTaskFileVersions(rows, roundMap);

                        var rework = reworkNumberByTask[t.Id];
                        var subFiles = subTasksByTask
                            .GetValueOrDefault(t.Id, new())
                            .Select(st => new SubTaskFilesNodeDto(
                                st.Id, st.Role, st.AssigneeName,
                                subTaskFilesByOwner.GetValueOrDefault(
                                    st.Id, Array.Empty<AttachmentDto>())))
                            .ToList();

                        return new TaskFilesNodeDto(
                            t.Id, rework, TaskChainResolver.ReworkLabel(rework), t.Status,
                            taskFiles, subFiles);
                    }).ToList()))
                .ToList();

            stageNodes.Add(new StageFilesNodeDto(
                stage.Id, stage.OrderNumber, stage.Name,
                stageFilesByOwner.GetValueOrDefault(stage.Id, Array.Empty<AttachmentDto>()),
                chains));
        }

        return Result.Success(new ContractFilesTreeDto(request.ContractId, stageNodes));
    }

    // Базовая проекция вложений (этапы/подзадачи) пачкой, сгруппированная по владельцу.
    private async Task<Dictionary<Guid, IReadOnlyList<AttachmentDto>>> LoadBasicFilesAsync(
        AttachmentOwnerType ownerType, IReadOnlyList<Guid> ownerIds, CancellationToken ct)
    {
        if (ownerIds.Count == 0)
            return new Dictionary<Guid, IReadOnlyList<AttachmentDto>>();

        var files = await _context.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == ownerType && ownerIds.Contains(a.OwnerId))
            // Kind значим только для документов этапа; у подзадач он null — сортировка по нему no-op.
            .OrderBy(a => a.Kind)
            .ThenByDescending(a => a.Version)
            .ThenBy(a => a.CreatedAt)
            .ProjectAttachmentDtos()
            .ToListAsync(ct);

        return files
            .GroupBy(a => a.OwnerId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<AttachmentDto>)g.ToList());
    }

    // Доступ к файлам ГК = доступ к карточке ГК (зеркало GetContractByIdQueryHandler):
    // РП — свой ГК; исполнитель — при наличии своих подзадач; МП/Админ — любой.
    private async Task<Result> CheckContractAccessAsync(Guid contractId, CancellationToken ct)
    {
        var role = _currentUser.Role;
        var userId = _currentUser.UserId;

        if (role == RoleNames.RP)
        {
            var ownerId = await _context.Contracts.AsNoTracking()
                .Where(c => c.Id == contractId)
                .Select(c => (Guid?)c.OwnerId)
                .FirstOrDefaultAsync(ct);

            if (ownerId is null)
                return Result.Failure(Error.ContractNotFound);

            return ownerId.Value == userId
                ? Result.Success()
                : Result.Failure(Error.ContractAccessDenied);
        }

        if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AsNoTracking().AnyAsync(
                st => st.Task.Stage.ContractId == contractId && st.AssigneeId == userId, ct);

            return hasSubTasks
                ? Result.Success()
                : Result.Failure(Error.ContractAccessDenied);
        }

        var exists = await _context.Contracts.AsNoTracking()
            .AnyAsync(c => c.Id == contractId, ct);

        return exists ? Result.Success() : Result.Failure(Error.ContractNotFound);
    }
}
