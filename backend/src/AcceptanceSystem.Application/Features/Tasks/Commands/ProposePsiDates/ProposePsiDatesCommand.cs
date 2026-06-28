using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ProposePsiDates;

// РП (владелец) / МП / Админ предлагает примерные даты ПСИ. Слоты не блокируют.
public sealed record ProposePsiDatesCommand(
    Guid TaskId,
    DateOnly PsiStartDate,
    DateOnly PsiEndDate) : IRequest<Result<TaskDto>>;
