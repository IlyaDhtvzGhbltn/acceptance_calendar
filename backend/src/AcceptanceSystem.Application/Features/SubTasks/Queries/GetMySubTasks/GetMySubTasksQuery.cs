using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Queries.GetMySubTasks;

public sealed record GetMySubTasksQuery(
    SubTaskStatus? Status = null,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<MySubTaskDto>>>;
