using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Auth.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Auth.Commands.UpdateProfile;

public sealed record UpdateProfileCommand(
    Guid UserId,
    string FullName,
    string Email) : IRequest<Result<UserDto>>;
