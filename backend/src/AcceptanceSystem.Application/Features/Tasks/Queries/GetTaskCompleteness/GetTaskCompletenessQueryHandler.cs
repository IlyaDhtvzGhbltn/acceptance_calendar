using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTaskCompleteness;

public sealed class GetTaskCompletenessQueryHandler
    : IRequestHandler<GetTaskCompletenessQuery, Result<TaskCompletenessDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IAttachmentAccessResolver _accessResolver;

    public GetTaskCompletenessQueryHandler(
        IApplicationDbContext context,
        IAttachmentAccessResolver accessResolver)
    {
        _context = context;
        _accessResolver = accessResolver;
    }

    public async Task<Result<TaskCompletenessDto>> Handle(
        GetTaskCompletenessQuery request, CancellationToken ct)
    {
        // Доступ к комплектности = доступ на чтение файлов задачи (МП/Админ; РП — владелец).
        var access = await _accessResolver.CheckReadAccessAsync(
            AttachmentOwnerType.Task, request.TaskId, ct);
        if (access.IsFailure)
            return Result.Failure<TaskCompletenessDto>(access.Error);

        var contractKind = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Id == request.TaskId)
            .Select(t => (ContractKind?)t.Stage.Contract.Kind)
            .FirstOrDefaultAsync(ct);

        if (contractKind is null)
            return Result.Failure<TaskCompletenessDto>(Error.TaskNotFound);

        var kind = contractKind.Value;

        // Требуемые позиции = активные типы, применимые к типу ГК задачи (матрица справочника).
        var requiredTypes = await _context.DocumentTypes.AsNoTracking()
            .Where(d => d.IsActive &&
                ((kind == ContractKind.Modernization && d.UsedInModernization)
                 || (kind == ContractKind.Maintenance && d.UsedInMaintenance)
                 || (kind == ContractKind.MaintenanceAdaptive && d.UsedInMaintenanceAdaptive)))
            .OrderBy(d => d.OrderNumber).ThenBy(d => d.Name)
            .Select(d => new { d.Id, d.Name, d.OrderNumber })
            .ToListAsync(ct);

        // Приложенные типы = различные DocumentTypeId среди живых файлов задачи (без типа — игнорируются).
        var providedTypeIds = await _context.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == AttachmentOwnerType.Task
                && a.OwnerId == request.TaskId
                && a.DocumentTypeId != null)
            .Select(a => a.DocumentTypeId!.Value)
            .Distinct()
            .ToListAsync(ct);

        var providedSet = providedTypeIds.ToHashSet();

        var items = requiredTypes
            .Select(d => new CompletenessItemDto(d.Id, d.Name, d.OrderNumber, providedSet.Contains(d.Id)))
            .ToList();

        var providedCount = items.Count(i => i.IsProvided);
        var dto = new TaskCompletenessDto(
            kind.ToString(), items.Count, providedCount,
            items.All(i => i.IsProvided), items);

        return Result.Success(dto);
    }
}
