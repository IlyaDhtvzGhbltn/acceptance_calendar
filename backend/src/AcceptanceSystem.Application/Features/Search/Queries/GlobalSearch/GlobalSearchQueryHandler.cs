using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Application.Features.Search.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Search.Queries.GlobalSearch;

public sealed class GlobalSearchQueryHandler
    : IRequestHandler<GlobalSearchQuery, Result<GlobalSearchResultDto>>
{
    // Сколько результатов отдаём в каждой группе палитры (не пагинируем — уточняй запрос).
    private const int Limit = 8;

    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GlobalSearchQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<GlobalSearchResultDto>> Handle(
        GlobalSearchQuery request,
        CancellationToken cancellationToken)
    {
        var term = (request.Term ?? string.Empty).Trim();
        if (term.Length < 2)
            return Result.Success(new GlobalSearchResultDto(
                Array.Empty<ContractDto>(), Array.Empty<TaskDto>()));

        // Регистронезависимо: .ToLower() → SQL lower(), .Contains() экранирует %/_ (wildcard-safe).
        // Не ILike — слой Application не ссылается на Npgsql-провайдер.
        var termLower = term.ToLowerInvariant();

        // --- Контракты: видимость как в GetContractsQueryHandler (РП — только свои) ---
        var contractsQuery = _context.Contracts.AsNoTracking().AsQueryable();
        if (_currentUser.Role == RoleNames.RP)
            contractsQuery = contractsQuery.Where(c => c.OwnerId == _currentUser.UserId);

        var contracts = await contractsQuery
            .Where(c => c.Number.ToLower().Contains(termLower)
                     || c.SystemName.ToLower().Contains(termLower))
            .OrderByDescending(c => c.CreatedAt)
            .Take(Limit)
            .Select(c => new ContractDto(
                c.Id, c.Number, c.EisLink, c.SystemName,
                c.Kind.ToString(), c.Status.ToString(),
                c.Owner.FullName, c.Stages.Count, c.CreatedAt))
            .ToListAsync(cancellationToken);

        // --- Задачи: видимость как в GetTasksQueryHandler ---
        var isExecutorRole = _currentUser.Role
            is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager;
        var currentUserId = _currentUser.UserId;

        var tasksQuery = await _context.AcceptanceTasks.AsNoTracking()
            .WhereVisibleToAsync(_context, _currentUser, cancellationToken);

        var tasks = await tasksQuery
            .Where(t => t.Stage.Contract.Number.ToLower().Contains(termLower)
                     || t.Stage.Contract.SystemName.ToLower().Contains(termLower)
                     || t.Stage.Name.ToLower().Contains(termLower))
            .OrderByDescending(t => t.CreatedAt)
            .Take(Limit)
            .Select(t => new TaskDto(
                t.Id, t.StageId, t.Stage.ContractId,
                t.Stage.Contract.Number, t.Stage.Contract.SystemName, t.Stage.Name,
                t.PlannedStartDate, t.PlannedEndDate,
                t.DesiredStartDate, t.DesiredEndDate, t.ActualEndDate,
                t.IsFinalDate, t.Status.ToString(), t.RejectionComment,
                t.CreatedById, t.CreatedBy.FullName,
                t.ValidatedBy != null ? t.ValidatedBy.FullName : null,
                t.ValidatedAt,
                t.ParentTaskId, t.RootTaskId, t.CreatedAt,
                isExecutorRole || t.CreatedById == currentUserId))
            .ToListAsync(cancellationToken);

        return Result.Success(new GlobalSearchResultDto(contracts, tasks));
    }
}
