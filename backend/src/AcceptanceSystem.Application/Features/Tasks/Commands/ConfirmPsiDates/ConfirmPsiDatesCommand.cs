using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ConfirmPsiDates;

// Любой МП / Админ согласует предложенные даты ПСИ — создаётся ПСИ-подзадача у валидатора.
public sealed record ConfirmPsiDatesCommand(Guid TaskId) : IRequest<Result<TaskDto>>;
