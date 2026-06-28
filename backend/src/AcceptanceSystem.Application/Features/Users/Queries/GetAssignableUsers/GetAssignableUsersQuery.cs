using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Users.Queries.GetAssignableUsers;

public sealed record GetAssignableUsersQuery(UserRole Role)
    : IRequest<Result<IReadOnlyList<AssignableUserDto>>>;
