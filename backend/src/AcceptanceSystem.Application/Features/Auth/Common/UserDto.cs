namespace AcceptanceSystem.Application.Features.Auth.Common;

public sealed record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    bool IsLead,
    DateTime CreatedAt);
