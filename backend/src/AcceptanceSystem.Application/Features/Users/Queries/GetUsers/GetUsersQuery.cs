using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Users.Queries.GetUsers;

public sealed record GetUsersQuery(
    UserRole? Role,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<UserDto>>>;
