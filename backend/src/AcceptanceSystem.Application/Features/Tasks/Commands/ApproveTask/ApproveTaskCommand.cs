using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ApproveTask;

// МП/Админ согласует задачу и назначает даты (если не были заданы при создании).
public sealed record ApproveTaskCommand(
    Guid TaskId,
    DateOnly PlannedStartDate,
    DateOnly PlannedEndDate) : IRequest<Result<TaskDto>>;
