using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Events.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Events.Queries.GetContractEvents;

public sealed class GetContractEventsQueryHandler
    : IRequestHandler<GetContractEventsQuery, Result<PagedList<EventDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetContractEventsQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<EventDto>>> Handle(
        GetContractEventsQuery request, CancellationToken cancellationToken)
    {
        var contractId = request.ContractId;
        var userId = _currentUser.UserId;
        var role = _currentUser.Role;

        // Ролевой доступ к ГК (как в GetContractByIdQueryHandler).
        if (role == RoleNames.RP)
        {
            var contract = await _context.Contracts
                .Where(c => c.Id == contractId)
                .Select(c => new { c.OwnerId })
                .FirstOrDefaultAsync(cancellationToken);

            if (contract is null)
                return Result.Failure<PagedList<EventDto>>(Error.ContractNotFound);
            if (contract.OwnerId != userId)
                return Result.Failure<PagedList<EventDto>>(Error.ContractAccessDenied);
        }
        else if (role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var hasSubTasks = await _context.SubTasks.AnyAsync(
                st => st.Task.Stage.ContractId == contractId && st.AssigneeId == userId,
                cancellationToken);

            if (!hasSubTasks)
                return Result.Failure<PagedList<EventDto>>(Error.ContractAccessDenied);
        }
        else
        {
            var exists = await _context.Contracts.AnyAsync(
                c => c.Id == contractId, cancellationToken);
            if (!exists)
                return Result.Failure<PagedList<EventDto>>(Error.ContractNotFound);
        }

        var stageIds = await _context.Stages
            .AsNoTracking()
            .Where(s => s.ContractId == contractId)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var taskIds = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => stageIds.Contains(t.StageId))
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

        var subTaskIds = await _context.SubTasks
            .AsNoTracking()
            .Where(st => taskIds.Contains(st.TaskId))
            .Select(st => st.Id)
            .ToListAsync(cancellationToken);

        var query = _context.Events
            .AsNoTracking()
            .Where(e =>
                (e.TargetType == EventTarget.Contract && e.ContractId == contractId) ||
                (e.TargetType == EventTarget.Stage && e.StageId != null && stageIds.Contains(e.StageId.Value)) ||
                (e.TargetType == EventTarget.Task && e.TaskId != null && taskIds.Contains(e.TaskId.Value)) ||
                (e.TargetType == EventTarget.SubTask && e.SubTaskId != null && subTaskIds.Contains(e.SubTaskId.Value)));

        var totalCount = await query.CountAsync(cancellationToken);

        var entries = await query
            .OrderByDescending(e => e.Sequence)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(e => new
            {
                e.Id,
                e.TargetType,
                e.TaskId,
                e.SubTaskId,
                e.StageId,
                e.Outcome,
                e.Kind,
                ActorName = e.Actor != null ? e.Actor.FullName : null,
                e.ActorRole,
                e.Comment,
                e.Severity,
                e.CreatedAt,
                e.Sequence,
            })
            .ToListAsync(cancellationToken);

        var entryStageIds = entries
            .Where(e => e.TargetType == EventTarget.Stage && e.StageId != null)
            .Select(e => e.StageId!.Value).Distinct().ToList();
        var entryTaskIds = entries
            .Where(e => e.TargetType == EventTarget.Task && e.TaskId != null)
            .Select(e => e.TaskId!.Value).Distinct().ToList();
        var entrySubTaskIds = entries
            .Where(e => e.TargetType == EventTarget.SubTask && e.SubTaskId != null)
            .Select(e => e.SubTaskId!.Value).Distinct().ToList();

        var contractNumber = await _context.Contracts
            .AsNoTracking()
            .Where(c => c.Id == contractId)
            .Select(c => c.Number)
            .FirstAsync(cancellationToken);

        var stageNames = await _context.Stages
            .AsNoTracking()
            .Where(s => entryStageIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Name, s.OrderNumber })
            .ToDictionaryAsync(s => s.Id, s => $"Этап {s.OrderNumber}: {s.Name}", cancellationToken);

        var taskNames = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => entryTaskIds.Contains(t.Id))
            .Select(t => new { t.Id, StageName = t.Stage.Name, t.PlannedStartDate, t.PlannedEndDate })
            .ToDictionaryAsync(
                t => t.Id,
                t => $"{t.StageName} ({t.PlannedStartDate:dd.MM.yyyy}–{t.PlannedEndDate:dd.MM.yyyy})",
                cancellationToken);

        var subTaskNames = await _context.SubTasks
            .AsNoTracking()
            .Where(st => entrySubTaskIds.Contains(st.Id))
            .Select(st => new { st.Id, st.Title, st.Role })
            .ToDictionaryAsync(
                st => st.Id,
                st => $"{st.Title} ({st.Role})",
                cancellationToken);

        var items = entries.Select(e =>
        {
            var entityName = e.TargetType switch
            {
                EventTarget.Contract => contractNumber,
                EventTarget.Stage => e.StageId != null ? stageNames.GetValueOrDefault(e.StageId.Value) : null,
                EventTarget.Task => e.TaskId != null ? taskNames.GetValueOrDefault(e.TaskId.Value) : null,
                EventTarget.SubTask => e.SubTaskId != null ? subTaskNames.GetValueOrDefault(e.SubTaskId.Value) : null,
                _ => null,
            };

            return new EventDto(
                e.Id,
                e.TargetType.ToString(),
                e.Outcome.ToString(),
                e.Kind.ToString(),
                e.ActorName,
                e.ActorRole,
                e.Comment,
                e.Severity != null ? e.Severity.ToString() : null,
                e.CreatedAt,
                e.Sequence,
                entityName);
        }).ToList();

        // Дотягиваем файлы кругов согласования к их событиям (reject/resubmit).
        var attachmentsByEvent = await _context.ProjectAttachmentsByEventsAsync(
            items.Select(i => i.Id).ToList(), cancellationToken);

        for (var i = 0; i < items.Count; i++)
        {
            if (attachmentsByEvent.TryGetValue(items[i].Id, out var attachments))
                items[i] = items[i] with { Attachments = attachments };
        }

        return Result.Success(new PagedList<EventDto>(items, totalCount, request.Page, request.PageSize));
    }
}
