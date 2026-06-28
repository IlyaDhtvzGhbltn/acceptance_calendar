using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Users.Commands.UpdateUser;

public sealed record UpdateUserCommand(
    Guid UserId,
    string FullName,
    string Email,
    UserRole Role,
    bool IsActive,
    bool IsLead = false) : IRequest<Result<UserDto>>;
