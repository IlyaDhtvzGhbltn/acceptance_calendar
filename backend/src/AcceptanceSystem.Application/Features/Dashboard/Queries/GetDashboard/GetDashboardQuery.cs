using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Dashboard.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Dashboard.Queries.GetDashboard;

public sealed record GetDashboardQuery : IRequest<Result<DashboardDto>>;
