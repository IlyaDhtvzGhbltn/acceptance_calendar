using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.SaveAssignment;

// Режим «Назначение подзадач»: МП/Админ декларативно задаёт желаемое состояние Pending-подзадач
// задачи (раздача файлов + сроки + исполнители + добавление/удаление) одним батчем. Доступен на
// Approved (с переводом в работу), Validated и Active (правка без смены статуса).
public sealed record SaveSubTaskAssignmentsCommand(
    Guid TaskId,
    IReadOnlyList<SubTaskAssignmentDraft> SubTasks)
    : IRequest<Result<IReadOnlyList<SubTaskDto>>>;

// Желаемое состояние одной подзадачи. Id == null — новая подзадача; иначе — существующая Pending.
// AttachmentIds — полный набор файлов задачи для этой подзадачи (реконсилируется на сервере).
public sealed record SubTaskAssignmentDraft(
    Guid? Id,
    SubTaskRole Role,
    Guid AssigneeId,
    string Title,
    DateOnly? StartDate,
    DateOnly? Deadline,
    IReadOnlyList<Guid> AttachmentIds);
