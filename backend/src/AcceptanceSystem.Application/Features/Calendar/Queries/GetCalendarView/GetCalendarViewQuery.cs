using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetCalendarView;

public sealed record GetCalendarViewQuery(DateOnly From, DateOnly To)
    : IRequest<Result<IReadOnlyList<CalendarTaskDto>>>;
