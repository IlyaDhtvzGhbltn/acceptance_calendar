using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Notifications.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Notifications.Queries.GetNotifications;

public sealed record GetNotificationsQuery(
    int Page = 1,
    int PageSize = 20,
    bool? UnreadOnly = null) : IRequest<Result<PagedList<NotificationDto>>>;
