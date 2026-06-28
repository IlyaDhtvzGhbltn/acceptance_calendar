using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.AddSubTask;

public sealed record AddSubTaskCommand(
    Guid TaskId,
    SubTaskRole Role,
    Guid AssigneeId,
    string Title,
    DateOnly? StartDate = null,
    DateOnly? Deadline = null) : IRequest<Result<SubTaskDto>>;
