using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.Users;

public sealed record CreateUserRequest(string FullName, string Email, string Password, UserRole Role, bool IsLead = false);
