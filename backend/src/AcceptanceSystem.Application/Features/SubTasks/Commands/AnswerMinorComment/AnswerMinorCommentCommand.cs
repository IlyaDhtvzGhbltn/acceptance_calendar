using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.AnswerMinorComment;

// Приёмка-с-замечаниями: РП отвечает (текст) на мелкое замечание → RemediationState=AnsweredByRp.
public sealed record AnswerMinorCommentCommand(Guid SubTaskId, string Response)
    : IRequest<Result<SubTaskDto>>;
