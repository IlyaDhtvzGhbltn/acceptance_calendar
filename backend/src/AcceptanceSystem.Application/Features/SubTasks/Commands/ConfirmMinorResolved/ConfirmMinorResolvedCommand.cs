using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ConfirmMinorResolved;

// Исполнитель-автор подтверждает устранение мелкого замечания (после ответа РП) →
// RemediationState=Resolved; устранение ждёт финальной приёмки МП/Админа (DecideMinorRemediation).
public sealed record ConfirmMinorResolvedCommand(Guid SubTaskId)
    : IRequest<Result<SubTaskDto>>;
