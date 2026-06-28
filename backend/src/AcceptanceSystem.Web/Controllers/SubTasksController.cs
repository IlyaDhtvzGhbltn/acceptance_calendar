using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTasks.Commands.AddSubTask;
using AcceptanceSystem.Application.Features.SubTasks.Commands.AnswerMinorComment;
using AcceptanceSystem.Application.Features.SubTasks.Commands.ConfirmMinorResolved;
using AcceptanceSystem.Application.Features.SubTasks.Commands.DecideMinorRemediation;
using AcceptanceSystem.Application.Features.SubTasks.Commands.DeleteSubTask;
using AcceptanceSystem.Application.Features.SubTasks.Commands.MakeDecision;
using AcceptanceSystem.Application.Features.SubTasks.Commands.MakePsiDecision;
using AcceptanceSystem.Application.Features.SubTasks.Commands.ReassignSubTask;
using AcceptanceSystem.Application.Features.SubTasks.Commands.SaveAssignment;
using AcceptanceSystem.Application.Features.SubTasks.Common;
using AcceptanceSystem.Application.Features.SubTasks.Queries.GetMySubTasks;
using AcceptanceSystem.Application.Features.SubTasks.Queries.GetSubTasksByTask;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.SubTasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubTasksController : ControllerBase
{
    private readonly ISender _sender;

    public SubTasksController(ISender sender)
    {
        _sender = sender;
    }

    // «Назначение подзадач»: МП/Админ одним батчем декларативно задаёт состав Pending-подзадач (файлы, сроки, исполнители, добавление/удаление).
    // На Approved задача уходит в работу; на Validated/Active — правка без смены статуса.
    [HttpPost("{taskId:guid}/assignments")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SubTaskDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SaveAssignments(
        Guid taskId,
        [FromBody] SaveSubTaskAssignmentsRequest request,
        CancellationToken cancellationToken)
    {
        var drafts = (request.SubTasks ?? new List<SubTaskAssignmentDraftRequest>())
            .Select(d => new SubTaskAssignmentDraft(
                d.Id, d.Role, d.AssigneeId, d.Title, d.StartDate, d.Deadline, d.AttachmentIds ?? new List<Guid>()))
            .ToList();

        var result = await _sender.Send(
            new SaveSubTaskAssignmentsCommand(taskId, drafts),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/decision")]
    [Authorize(Policy = "RequireExecutorOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MakeDecision(
        Guid id,
        [FromBody] MakeDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new MakeDecisionCommand(id, request.IsApproved, request.Comment, request.Severity),
            cancellationToken);

        return result.ToActionResult();
    }

    // Решение по ПСИ-подзадаче: МП-валидатор (или Админ) — нет замечаний / критичное / мелкое.
    [HttpPost("{id:guid}/psi-decision")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MakePsiDecision(
        Guid id,
        [FromBody] MakePsiDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new MakePsiDecisionCommand(id, request.IsApproved, request.Comment, request.Severity, request.RecordLink),
            cancellationToken);

        return result.ToActionResult();
    }

    // Приёмка-с-замечаниями: РП-владелец (или Админ) отвечает на мелкое замечание.
    [HttpPost("{id:guid}/answer-minor")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AnswerMinor(
        Guid id,
        [FromBody] AnswerMinorCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new AnswerMinorCommentCommand(id, request.Response ?? string.Empty),
            cancellationToken);

        return result.ToActionResult();
    }

    // Приёмка-с-замечаниями: автор замечания (или Админ) подтверждает устранение; авторство (AssigneeId) проверяет хендлер.
    // Политику не сужаем до исполнителей — автором ПСИ-замечания может быть МП.
    [HttpPost("{id:guid}/confirm-minor")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmMinor(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ConfirmMinorResolvedCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    // Приёмка-с-замечаниями: МП/Админ выносит финальное решение по устранению (принять/отклонить).
    [HttpPost("{id:guid}/decide-minor")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DecideMinor(
        Guid id,
        [FromBody] DecideMinorRemediationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new DecideMinorRemediationCommand(id, request.IsAccepted, request.RejectionReason, request.AttachmentIds),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("my")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<PagedList<MySubTaskDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMy(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        SubTaskStatus? statusEnum = null;
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<SubTaskStatus>(status, out var parsed))
            statusEnum = parsed;

        var result = await _sender.Send(
            new GetMySubTasksQuery(statusEnum, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("by-task/{taskId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SubTaskDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetSubTasksByTaskQuery(taskId),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{taskId:guid}/add")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Add(
        Guid taskId,
        [FromBody] AddSubTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new AddSubTaskCommand(taskId, request.Role, request.AssigneeId, request.Title, request.StartDate, request.Deadline),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPatch("{id:guid}/reassign")]
    // Доступ решает handler: МП/Админ или лид той же роли — поэтому без RequireMPOrAdmin.
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<SubTaskDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reassign(
        Guid id,
        [FromBody] ReassignSubTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ReassignSubTaskCommand(id, request.AssigneeId),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new DeleteSubTaskCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }
}
