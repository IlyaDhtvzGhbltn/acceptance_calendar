using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.Users;

public sealed record UpdateUserRequest(string FullName, string Email, UserRole Role, bool IsActive, bool IsLead = false);
