using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Events.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Events.Queries.GetEvents;

public sealed class GetEventsQueryHandler
    : IRequestHandler<GetEventsQuery, Result<PagedList<EventDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetEventsQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<EventDto>>> Handle(
        GetEventsQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Events.AsNoTracking().AsQueryable();

        if (request.TargetType.HasValue && request.TargetId.HasValue)
        {
            var targetId = request.TargetId.Value;
            query = request.TargetType.Value switch
            {
                EventTarget.Task => query.Where(e => e.TaskId == targetId),
                EventTarget.SubTask => query.Where(e => e.SubTaskId == targetId),
                EventTarget.Stage => query.Where(e => e.StageId == targetId),
                EventTarget.Contract => query.Where(e => e.ContractId == targetId),
                _ => query,
            };
        }

        if (_currentUser.Role is RoleNames.RP)
        {
            var ownContractIds = await _context.Contracts
                .AsNoTracking()
                .Where(c => c.OwnerId == _currentUser.UserId)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            var ownStageIds = await _context.Stages
                .AsNoTracking()
                .Where(s => ownContractIds.Contains(s.ContractId))
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);

            var ownTaskIds = await _context.AcceptanceTasks
                .AsNoTracking()
                .Where(t => ownStageIds.Contains(t.StageId))
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);

            var ownSubTaskIds = await _context.SubTasks
                .AsNoTracking()
                .Where(st => ownTaskIds.Contains(st.TaskId))
                .Select(st => st.Id)
                .ToListAsync(cancellationToken);

            query = query.Where(e =>
                (e.TaskId != null && ownTaskIds.Contains(e.TaskId.Value)) ||
                (e.SubTaskId != null && ownSubTaskIds.Contains(e.SubTaskId.Value)) ||
                (e.StageId != null && ownStageIds.Contains(e.StageId.Value)) ||
                (e.ContractId != null && ownContractIds.Contains(e.ContractId.Value)));
        }
        else if (_currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var assignedTaskIds = await _context.SubTasks
                .AsNoTracking()
                .Where(st => st.AssigneeId == _currentUser.UserId)
                .Select(st => st.TaskId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var assignedStageIds = await _context.AcceptanceTasks
                .AsNoTracking()
                .Where(t => assignedTaskIds.Contains(t.Id))
                .Select(t => t.StageId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var assignedContractIds = await _context.Stages
                .AsNoTracking()
                .Where(s => assignedStageIds.Contains(s.Id))
                .Select(s => s.ContractId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var assignedSubTaskIds = await _context.SubTasks
                .AsNoTracking()
                .Where(st => st.AssigneeId == _currentUser.UserId)
                .Select(st => st.Id)
                .ToListAsync(cancellationToken);

            query = query.Where(e =>
                (e.TaskId != null && assignedTaskIds.Contains(e.TaskId.Value)) ||
                (e.SubTaskId != null && assignedSubTaskIds.Contains(e.SubTaskId.Value)) ||
                (e.StageId != null && assignedStageIds.Contains(e.StageId.Value)) ||
                (e.ContractId != null && assignedContractIds.Contains(e.ContractId.Value)));
        }
        // МП и Админ видят всё — без фильтрации.

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(e => e.Sequence)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(e => new EventDto(
                e.Id,
                e.TargetType.ToString(),
                e.Outcome.ToString(),
                e.Kind.ToString(),
                e.Actor != null ? e.Actor.FullName : null,
                e.ActorRole,
                e.Comment,
                e.Severity != null ? e.Severity.ToString() : null,
                e.CreatedAt,
                e.Sequence,
                null))
            .ToListAsync(cancellationToken);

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
