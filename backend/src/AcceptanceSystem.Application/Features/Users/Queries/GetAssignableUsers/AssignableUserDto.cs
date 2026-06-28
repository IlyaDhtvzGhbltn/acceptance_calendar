namespace AcceptanceSystem.Application.Features.Users.Queries.GetAssignableUsers;

// Лёгкий список исполнителей роли для смены исполнителя подзадачи (доступен лиду, не только МП/Админу).
public sealed record AssignableUserDto(Guid Id, string FullName);
