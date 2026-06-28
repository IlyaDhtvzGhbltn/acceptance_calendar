namespace AcceptanceSystem.Application.Features.Notifications.Common;

public sealed record NotificationDto(
    Guid Id,
    string Kind,
    string Payload,
    DateTime? ReadAt,
    DateTime CreatedAt);
