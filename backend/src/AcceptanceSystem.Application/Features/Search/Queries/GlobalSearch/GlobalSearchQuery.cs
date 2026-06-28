using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Search.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Search.Queries.GlobalSearch;

public sealed record GlobalSearchQuery(string Term) : IRequest<Result<GlobalSearchResultDto>>;
