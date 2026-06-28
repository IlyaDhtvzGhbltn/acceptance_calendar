using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler
    : IRequestHandler<GetUsersQuery, Result<PagedList<UserDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GetUsersQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<Result<PagedList<UserDto>>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.Role is not (RoleNames.Admin or RoleNames.MP))
            return Result.Failure<PagedList<UserDto>>(Error.UserAccessDenied);

        var query = _context.Users.AsNoTracking().AsQueryable();

        if (request.Role.HasValue)
            query = query.Where(u => u.Role == request.Role.Value);

        query = query.OrderBy(u => u.FullName);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UserDto(
                u.Id,
                u.FullName,
                u.Email,
                u.Role.ToString(),
                u.IsActive,
                u.IsLead,
                u.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedList<UserDto>(items, totalCount, request.Page, request.PageSize));
    }
}
