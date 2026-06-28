using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.MakePsiDecision;

// Решение МП-валидатора по ПСИ-подзадаче: нет замечаний (approve) / критичное (допоказ) / мелкое.
// RecordLink — необязательная ссылка на запись ПСИ (рабочая группа/протокол — вне системы).
public sealed record MakePsiDecisionCommand(
    Guid SubTaskId,
    bool IsApproved,
    string? Comment,
    string? Severity,
    string? RecordLink) : IRequest<Result<SubTaskDto>>;
