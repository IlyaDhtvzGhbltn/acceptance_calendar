using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandHandler
    : IRequestHandler<UpdateUserCommand, Result<UserDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public UpdateUserCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<Result<UserDto>> Handle(
        UpdateUserCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.Role is not RoleNames.Admin)
            return Result.Failure<UserDto>(Error.UserAccessDenied);

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (user is null)
            return Result.Failure<UserDto>(Error.UserNotFound);

        var emailNormalized = request.Email.Trim().ToLowerInvariant();

        var emailTaken = await _context.Users
            .AnyAsync(u => u.Email == emailNormalized && u.Id != request.UserId, cancellationToken);

        if (emailTaken)
            return Result.Failure<UserDto>(Error.EmailAlreadyExists);

        if (user.Id == _currentUserService.UserId)
        {
            if (request.Role != user.Role)
                return Result.Failure<UserDto>(Error.UserCannotModifySelf);
            if (!request.IsActive)
                return Result.Failure<UserDto>(Error.UserCannotModifySelf);
        }

        user.UpdateProfile(request.FullName, request.Email);
        user.SetRole(request.Role);

        if (request.IsActive && !user.IsActive)
            user.Activate();
        else if (!request.IsActive && user.IsActive)
            user.Deactivate();

        // Лидом может быть только активный пользователь исполнительской роли.
        var wantLead = request.IsLead && request.IsActive && User.IsLeadEligible(request.Role);
        if (wantLead && !user.IsLead)
        {
            // Снимаем прежнего лида отдельным сохранением — иначе частичный уникальный индекс
            // (один лид на роль) сработает при повышении нового.
            await DemoteCurrentLeadAsync(request.Role, user.Id, cancellationToken);
            user.PromoteToLead();
        }
        else if (!wantLead && user.IsLead)
        {
            user.DemoteFromLead();
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(new UserDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            user.IsActive,
            user.IsLead,
            user.CreatedAt));
    }

    private async Task DemoteCurrentLeadAsync(UserRole role, Guid exceptUserId, CancellationToken ct)
    {
        var currentLeads = await _context.Users
            .Where(u => u.Role == role && u.IsLead && u.Id != exceptUserId)
            .ToListAsync(ct);

        if (currentLeads.Count == 0)
            return;

        foreach (var lead in currentLeads)
            lead.DemoteFromLead();

        await _context.SaveChangesAsync(ct);
    }
}
