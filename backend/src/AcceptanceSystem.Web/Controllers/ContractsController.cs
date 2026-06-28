using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Commands.CreateContract;
using AcceptanceSystem.Application.Features.Contracts.Commands.DeleteContract;
using AcceptanceSystem.Application.Features.Contracts.Commands.UpdateContract;
using AcceptanceSystem.Application.Features.Contracts.Common;
using AcceptanceSystem.Application.Features.Contracts.Queries.GetContractById;
using AcceptanceSystem.Application.Features.Contracts.Queries.GetContractFiles;
using AcceptanceSystem.Application.Features.Contracts.Queries.GetContracts;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Web.Extensions;
using AcceptanceSystem.Web.Models;
using AcceptanceSystem.Web.Models.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContractsController : ControllerBase
{
    private readonly ISender _sender;

    public ContractsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<ContractDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateContractRequest request,
        CancellationToken cancellationToken)
    {
        var stages = request.Stages
            .Select(s => new CreateContractStageItem(s.Name, s.PlannedDate))
            .ToList();

        var result = await _sender.Send(
            new CreateContractCommand(request.Number, request.EisLink, request.SystemName, request.Kind, stages),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<ContractDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateContractRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateContractCommand(id, request.Number, request.EisLink, request.SystemName, request.Kind),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireRPOrMPOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new DeleteContractCommand(id),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<PagedList<ContractDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(
        [FromQuery] ContractStatus? status,
        [FromQuery] ContractKind? kind,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(
            new GetContractsQuery(status, kind, page, pageSize),
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ContractDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetContractByIdQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }

    // Дерево файлов ГК (этапы → цепочки доработок → задачи/подзадачи). Доступ — как к карточке ГК
    // (внутри запроса): РП — свой ГК, исполнитель — при наличии подзадач, МП/Админ — любой.
    [HttpGet("{id:guid}/files")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ContractFilesTreeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFiles(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetContractFilesQuery(id),
            cancellationToken);

        return result.ToActionResult();
    }
}
