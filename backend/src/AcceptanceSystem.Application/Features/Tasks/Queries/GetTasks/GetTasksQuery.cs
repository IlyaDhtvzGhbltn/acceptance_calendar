using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasks;

public sealed record GetTasksQuery(
    Domain.Enums.TaskStatus? Status = null,
    string? StatusGroup = null,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<TaskDto>>>;
