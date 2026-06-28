using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandler
    : IRequestHandler<CreateUserCommand, Result<UserDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        IPasswordHasher passwordHasher)
    {
        _context = context;
        _currentUserService = currentUserService;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<UserDto>> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.Role is not RoleNames.Admin)
            return Result.Failure<UserDto>(Error.UserAccessDenied);

        var emailNormalized = request.Email.Trim().ToLowerInvariant();

        var emailTaken = await _context.Users
            .AnyAsync(u => u.Email == emailNormalized, cancellationToken);

        if (emailTaken)
            return Result.Failure<UserDto>(Error.EmailAlreadyExists);

        var passwordHash = _passwordHasher.Hash(request.Password);

        var user = User.Create(request.FullName, request.Email, request.Role, passwordHash);

        if (request.IsLead && User.IsLeadEligible(request.Role))
        {
            // Снимаем прежнего лида отдельным сохранением — иначе частичный уникальный индекс
            // (один лид на роль) сработает при вставке нового.
            await DemoteCurrentLeadAsync(request.Role, user.Id, cancellationToken);
            user.PromoteToLead();
        }

        _context.Users.Add(user);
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
