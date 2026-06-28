using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.DecideMinorRemediation;

// МП/Админ выносит финальное решение по устранению мелкого замечания (после подтверждения
// исполнителем): IsAccepted=true → Accepted (закрывает ГК); false → Open + причина (новый круг).
public sealed record DecideMinorRemediationCommand(
    Guid SubTaskId,
    bool IsAccepted,
    string? RejectionReason,
    IReadOnlyList<Guid>? AttachmentIds = null) : IRequest<Result<SubTaskDto>>;
