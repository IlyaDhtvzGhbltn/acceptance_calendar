using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Users.Queries.GetUserById;

public sealed record GetUserByIdQuery(Guid UserId) : IRequest<Result<UserDto>>;
