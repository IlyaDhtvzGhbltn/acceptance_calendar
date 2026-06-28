using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Tasks.Commands.ActivateTasks;
using AcceptanceSystem.Application.Features.Tasks.Commands.ApproveTask;
using AcceptanceSystem.Application.Features.Tasks.Commands.CancelTask;
using AcceptanceSystem.Application.Features.Tasks.Commands.ConfirmPsiDates;
using AcceptanceSystem.Application.Features.Tasks.Commands.CreateTask;
using AcceptanceSystem.Application.Features.Tasks.Commands.ProposePsiDates;
using AcceptanceSystem.Application.Features.Tasks.Commands.DeleteTask;
using AcceptanceSystem.Application.Features.Tasks.Commands.RejectTask;
using AcceptanceSystem.Application.Features.Tasks.Commands.ResubmitTask;
using AcceptanceSystem.Application.Features.SubTasks.Commands.ReviewComments;
using AcceptanceSystem.Application.Features.Tasks.Commands.UpdateDesiredWindow;
using AcceptanceSystem.Application.Features.Tasks.Commands.UpdateTaskDates;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskById;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskChainFiles;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskCompleteness;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetValidationThread;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetTasks;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetTasksBoard;
using AcceptanceSystem.Application.Features.Tasks.Queries.GetTasksByStage;
using AcceptanceSystem.Web.Extensions;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ISender _sender;

    public TasksController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<PagedList<TaskDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? statusGroup,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        TaskStatus? statusEnum = null;
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<TaskStatus>(status, out var parsed))
            statusEnum = parsed;

        var result = await _sender.Send(
            new GetTasksQuery(statusEnum, statusGroup, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("board")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TaskBoardColumnDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBoard(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTasksBoardQuery(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new CreateTaskCommand(
                request.StageId, request.PlannedStartDate, request.PlannedEndDate, request.ParentTaskId,
                request.DesiredStartDate, request.DesiredEndDate, request.Comment),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(
        Guid id,
        [FromBody] ApproveTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ApproveTaskCommand(id, request.PlannedStartDate, request.PlannedEndDate),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new RejectTaskCommand(id, request.Comment, request.AttachmentIds),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/resubmit")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Resubmit(
        Guid id,
        [FromBody] ResubmitTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ResubmitTaskCommand(id, request.Comment, request.AttachmentIds),
            cancellationToken);

        return result.ToActionResult();
    }

    // Проверка легитимности замечаний (вето МП): по каждому — подтвердить/снять.
    [HttpPost("{id:guid}/review-comments")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReviewComments(
        Guid id,
        [FromBody] ReviewCommentsRequest request,
        CancellationToken cancellationToken)
    {
        var verdicts = (request.Verdicts ?? new List<CommentVerdictRequest>())
            .Select(v => new CommentVerdict(v.SubTaskId, v.IsLegitimate, v.DismissalReason))
            .ToList();

        var result = await _sender.Send(
            new ReviewCommentsCommand(id, verdicts),
            cancellationToken);

        return result.ToActionResult();
    }

    // Стадия ПСИ: РП-владелец / МП / Админ предлагает примерные даты ПСИ.
    [HttpPost("{id:guid}/propose-psi-dates")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ProposePsiDates(
        Guid id,
        [FromBody] ProposePsiDatesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ProposePsiDatesCommand(id, request.PsiStartDate, request.PsiEndDate),
            cancellationToken);

        return result.ToActionResult();
    }

    // Стадия ПСИ: любой МП / Админ согласует даты — создаётся ПСИ-подзадача у валидатора.
    [HttpPost("{id:guid}/confirm-psi-dates")]
    [Authorize(Policy = "RequireMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmPsiDates(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ConfirmPsiDatesCommand(id), cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new CancelTaskCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}/dates")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDates(
        Guid id,
        [FromBody] UpdateTaskDatesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateTaskDatesCommand(id, request.NewStartDate, request.NewEndDate),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}/desired-window")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDesiredWindow(
        Guid id,
        [FromBody] UpdateDesiredWindowRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateDesiredWindowCommand(id, request.DesiredStartDate, request.DesiredEndDate),
            cancellationToken);

        return result.ToActionResult();
    }

    // Удаление задачи (soft-delete) — только администратор; РП/МП используют «Отменить».
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireAdmin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new DeleteTaskCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("activate")]
    [Authorize(Policy = "RequireAdmin")]
    [ProducesResponseType(typeof(ApiResponse<ActivateTasksResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Activate(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ActivateTasksCommand(),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<TaskDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetTaskByIdQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }

    // Тред согласования РП↔МП (круги отклонение/переотправка). Гард ролей — внутри запроса:
    // МП/Админ, РП-владелец ГК; исполнитель — если назначен на подзадачу (read-only).
    [HttpGet("{id:guid}/validation-thread")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ValidationThreadDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetValidationThread(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetValidationThreadQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }

    // Файлы всей цепочки доработок задачи (по RootTaskId) с меткой «Исходная приёмка»/«Доработка N».
    // Доступ — как к карточке задачи (внутри запроса): МП/Админ, РП-владелец, исполнитель с подзадачей.
    [HttpGet("{id:guid}/chain-files")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttachmentDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChainFiles(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetTaskChainFilesQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }

    // Контроль комплектности документов задачи по типу ГК (МП/Админ; РП — владелец).
    [HttpGet("{id:guid}/completeness")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<TaskCompletenessDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCompleteness(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetTaskCompletenessQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("by-stage/{stageId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TaskDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByStage(
        Guid stageId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetTasksByStageQuery(stageId),
            cancellationToken);

        return result.ToActionResult();
    }
}
