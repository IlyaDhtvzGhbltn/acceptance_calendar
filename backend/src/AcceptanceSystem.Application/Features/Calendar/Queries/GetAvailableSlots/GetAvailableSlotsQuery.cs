using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetAvailableSlots;

public sealed record GetAvailableSlotsQuery(DateOnly From, DateOnly To)
    : IRequest<Result<IReadOnlyList<DateSlotDto>>>;
