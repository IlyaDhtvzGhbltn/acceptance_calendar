using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskCompleteness;

public sealed record GetTaskCompletenessQuery(Guid TaskId) : IRequest<Result<TaskCompletenessDto>>;
