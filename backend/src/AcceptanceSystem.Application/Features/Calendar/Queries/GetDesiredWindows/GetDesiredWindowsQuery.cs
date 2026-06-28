using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetDesiredWindows;

public sealed record GetDesiredWindowsQuery(DateOnly From, DateOnly To)
    : IRequest<Result<IReadOnlyList<DesiredWindowDto>>>;
