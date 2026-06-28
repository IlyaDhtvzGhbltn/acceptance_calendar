using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasksBoard;

public sealed record GetTasksBoardQuery : IRequest<Result<IReadOnlyList<TaskBoardColumnDto>>>;
