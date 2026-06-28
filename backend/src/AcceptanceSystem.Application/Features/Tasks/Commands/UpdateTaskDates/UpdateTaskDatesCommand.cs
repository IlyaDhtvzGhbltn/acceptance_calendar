using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.UpdateTaskDates;

public sealed record UpdateTaskDatesCommand(
    Guid TaskId,
    DateOnly NewStartDate,
    DateOnly NewEndDate) : IRequest<Result<TaskDto>>;
