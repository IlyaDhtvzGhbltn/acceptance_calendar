using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Events.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.Events.Queries.GetEvents;

public sealed record GetEventsQuery(
    EventTarget? TargetType = null,
    Guid? TargetId = null,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<EventDto>>>;
