using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.MakeDecision;

public sealed record MakeDecisionCommand(
    Guid SubTaskId,
    bool IsApproved,
    string? Comment,
    string? Severity) : IRequest<Result<SubTaskDto>>;
