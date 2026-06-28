using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Users.Queries.GetAssignableUsers;

public sealed class GetAssignableUsersQueryHandler
    : IRequestHandler<GetAssignableUsersQuery, Result<IReadOnlyList<AssignableUserDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetAssignableUsersQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<AssignableUserDto>>> Handle(
        GetAssignableUsersQuery request,
        CancellationToken cancellationToken)
    {
        if (!await IsAuthorizedAsync(request.Role, cancellationToken))
            return Result.Failure<IReadOnlyList<AssignableUserDto>>(Error.UserAccessDenied);

        var items = await _context.Users.AsNoTracking()
            .Where(u => u.Role == request.Role && u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new AssignableUserDto(u.Id, u.FullName))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<AssignableUserDto>>(items);
    }

    // Видят МП/Админ (любая роль) и лид — только по своей роли (раздаёт работу своей команде).
    private async Task<bool> IsAuthorizedAsync(UserRole role, CancellationToken ct)
    {
        if (_currentUser.Role is RoleNames.MP or RoleNames.Admin)
            return true;

        var actor = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == _currentUser.UserId && u.IsActive, ct);

        return actor is { IsLead: true } && actor.Role == role;
    }
}
