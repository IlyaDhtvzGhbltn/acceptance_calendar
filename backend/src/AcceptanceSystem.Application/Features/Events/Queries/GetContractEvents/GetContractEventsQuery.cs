using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Events.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Events.Queries.GetContractEvents;

public sealed record GetContractEventsQuery(
    Guid ContractId,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<EventDto>>>;
