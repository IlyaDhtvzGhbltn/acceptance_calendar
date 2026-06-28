using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.UpdateDesiredWindow;

// РП (владелец) / МП / Админ правит окно-пожелание до согласования.
// Обе даты null = очистить пожелание.
public sealed record UpdateDesiredWindowCommand(
    Guid TaskId,
    DateOnly? DesiredStartDate,
    DateOnly? DesiredEndDate) : IRequest<Result<TaskDto>>;
