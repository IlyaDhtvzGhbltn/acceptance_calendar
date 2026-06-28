using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.CreateTask;

// РП создаёт задачу без дат (их назначает МП при согласовании); МП/Админ может задать сразу.
// DesiredStart/EndDate — необязательное окно-пожелание РП. Comment обязателен при доработке
// (ParentTaskId): «что исправлено» — ложится в Details аудита и становится подачей РП в треде.
public sealed record CreateTaskCommand(
    Guid StageId,
    DateOnly? PlannedStartDate = null,
    DateOnly? PlannedEndDate = null,
    Guid? ParentTaskId = null,
    DateOnly? DesiredStartDate = null,
    DateOnly? DesiredEndDate = null,
    string? Comment = null) : IRequest<Result<TaskDto>>;
