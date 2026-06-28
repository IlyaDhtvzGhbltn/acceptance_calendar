using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Roadmap.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Roadmap.Queries.GetRoadmap;

public sealed record GetRoadmapQuery() : IRequest<Result<RoadmapDto>>;
