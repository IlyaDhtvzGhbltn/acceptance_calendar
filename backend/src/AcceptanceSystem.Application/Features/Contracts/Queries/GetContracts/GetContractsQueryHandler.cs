using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContracts;

public sealed class GetContractsQueryHandler
    : IRequestHandler<GetContractsQuery, Result<PagedList<ContractDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetContractsQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<ContractDto>>> Handle(
        GetContractsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.Contracts.AsNoTracking().AsQueryable();

        if (_currentUser.Role == RoleNames.RP)
            query = query.Where(c => c.OwnerId == _currentUser.UserId);

        if (request.Status.HasValue)
            query = query.Where(c => c.Status == request.Status.Value);

        if (request.Kind.HasValue)
            query = query.Where(c => c.Kind == request.Kind.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new ContractDto(
                c.Id, c.Number, c.EisLink, c.SystemName,
                c.Kind.ToString(), c.Status.ToString(),
                c.Owner.FullName, c.Stages.Count, c.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedList<ContractDto>(
            items, totalCount, request.Page, request.PageSize));
    }
}
