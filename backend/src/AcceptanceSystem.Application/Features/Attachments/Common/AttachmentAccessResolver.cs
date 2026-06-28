using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Attachments.Common;

// Единая точка проверки доступа к вложениям по уровню владельца (Stage/Task/SubTask). Повторяет
// ролевую видимость из GetTaskByIdQueryHandler — вложение нельзя получить в обход прав на сущность.
public interface IAttachmentAccessResolver
{
    Task<Result> CheckUploadAccessAsync(AttachmentOwnerType ownerType, Guid ownerId, CancellationToken ct);
    Task<Result> CheckReadAccessAsync(AttachmentOwnerType ownerType, Guid ownerId, CancellationToken ct);
    Task<Result> CheckDownloadAccessAsync(Attachment attachment, CancellationToken ct);
    Task<Result> CheckDeleteAccessAsync(Attachment attachment, CancellationToken ct);
}

internal sealed class AttachmentAccessResolver : IAttachmentAccessResolver
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public AttachmentAccessResolver(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result> CheckUploadAccessAsync(
        AttachmentOwnerType ownerType, Guid ownerId, CancellationToken ct) => ownerType switch
    {
        AttachmentOwnerType.Stage => await CheckStageOwnerAsync(ownerId, ct),
        AttachmentOwnerType.Task => await CheckTaskOwnerAsync(ownerId, ct),
        AttachmentOwnerType.SubTask => await CheckSubTaskUploadAsync(ownerId, ct),
        _ => Result.Failure(Error.FileAccessDenied)
    };

    public async Task<Result> CheckReadAccessAsync(
        AttachmentOwnerType ownerType, Guid ownerId, CancellationToken ct) => ownerType switch
    {
        AttachmentOwnerType.Stage => await CheckStageOwnerAsync(ownerId, ct),
        AttachmentOwnerType.Task => await CheckTaskReadAsync(ownerId, ct),
        AttachmentOwnerType.SubTask => await CheckSubTaskReadAsync(ownerId, ct),
        _ => Result.Failure(Error.FileAccessDenied)
    };

    // Скачивание: сверх прав по владельцу исполнитель может скачать файл ЗАДАЧИ, привязанный МП/Админом
    // к его подзадаче (раздача файлов).
    public async Task<Result> CheckDownloadAccessAsync(Attachment attachment, CancellationToken ct)
    {
        var ownerAccess = await CheckReadAccessAsync(attachment.OwnerType, attachment.OwnerId, ct);
        if (ownerAccess.IsSuccess)
            return ownerAccess;

        if (attachment.OwnerType == AttachmentOwnerType.Task
            && _currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var linkedToMine = await _context.SubTaskAttachmentLinks.AsNoTracking()
                .AnyAsync(l => l.AttachmentId == attachment.Id
                    && l.SubTask.AssigneeId == _currentUser.UserId, ct);

            if (linkedToMine)
                return Result.Success();

            // Лента файлов цепочки доработок (V3.16): исполнитель видит файлы всех кругов, если назначен
            // на подзадачу любого из них — значит может и скачать (иначе «показали, но не дать» для соседнего круга).
            var ownerRootTaskId = await _context.AcceptanceTasks.AsNoTracking()
                .Where(t => t.Id == attachment.OwnerId)
                .Select(t => (Guid?)t.RootTaskId)
                .FirstOrDefaultAsync(ct);

            if (ownerRootTaskId is { } rootTaskId)
            {
                var assignedInChain = await _context.SubTasks.AsNoTracking()
                    .AnyAsync(st => st.Task.RootTaskId == rootTaskId
                        && st.AssigneeId == _currentUser.UserId, ct);

                if (assignedInChain)
                    return Result.Success();
            }
        }

        return ownerAccess;
    }

    // Удаление: МП/Админ — любой уровень; РП-владелец ГК — только файлы СВОЕЙ задачи и только до
    // согласования (IsFinalDate=false: до Approve РП ведёт комплект). Файлы этапа и подзадачи РП не трогает.
    public async Task<Result> CheckDeleteAccessAsync(Attachment attachment, CancellationToken ct)
    {
        if (_currentUser.Role is RoleNames.MP or RoleNames.Admin)
            return Result.Success();

        if (_currentUser.Role == RoleNames.RP && attachment.OwnerType == AttachmentOwnerType.Task)
        {
            var task = await _context.AcceptanceTasks.AsNoTracking()
                .Where(t => t.Id == attachment.OwnerId)
                .Select(t => new { t.Stage.Contract.OwnerId, t.IsFinalDate })
                .FirstOrDefaultAsync(ct);

            if (task is null)
                return Result.Failure(Error.FileNotFound);

            if (!task.IsFinalDate && task.OwnerId == _currentUser.UserId)
                return Result.Success();
        }

        return Result.Failure(Error.FileAccessDenied);
    }

    // Stage: Admin/MP всегда; RP — только владелец ГК этапа.
    private async Task<Result> CheckStageOwnerAsync(Guid stageId, CancellationToken ct)
    {
        var ownerId = await _context.Stages.AsNoTracking()
            .Where(s => s.Id == stageId)
            .Select(s => (Guid?)s.Contract.OwnerId)
            .FirstOrDefaultAsync(ct);

        if (ownerId is null)
            return Result.Failure(Error.StageNotFound);

        return CheckContractOwnerRole(ownerId.Value, Error.StageAccessDenied);
    }

    // Task: Admin/MP всегда; RP — только владелец ГК задачи.
    private async Task<Result> CheckTaskOwnerAsync(Guid taskId, CancellationToken ct)
    {
        var ownerId = await _context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Id == taskId)
            .Select(t => (Guid?)t.Stage.Contract.OwnerId)
            .FirstOrDefaultAsync(ct);

        if (ownerId is null)
            return Result.Failure(Error.TaskNotFound);

        return CheckContractOwnerRole(ownerId.Value, Error.TaskAccessDenied);
    }

    // Task чтение: МП/Админ и РП-владелец — всегда; исполнитель — если назначен на подзадачу
    // этой задачи (вкладка «Файлы» прозрачна для всех ролей карточки). Upload/Delete не ослабляются.
    private async Task<Result> CheckTaskReadAsync(Guid taskId, CancellationToken ct)
    {
        var ownerAccess = await CheckTaskOwnerAsync(taskId, ct);
        if (ownerAccess.IsSuccess)
            return ownerAccess;

        if (_currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
        {
            var assignedToTask = await _context.SubTasks.AsNoTracking()
                .AnyAsync(st => st.TaskId == taskId && st.AssigneeId == _currentUser.UserId, ct);

            if (assignedToTask)
                return Result.Success();
        }

        return ownerAccess;
    }

    // SubTask чтение: Admin/MP всегда; исполнитель — только своя подзадача; RP не видит подзадачи.
    private async Task<Result> CheckSubTaskReadAsync(Guid subTaskId, CancellationToken ct)
    {
        var assigneeId = await _context.SubTasks.AsNoTracking()
            .Where(st => st.Id == subTaskId)
            .Select(st => (Guid?)st.AssigneeId)
            .FirstOrDefaultAsync(ct);

        if (assigneeId is null)
            return Result.Failure(Error.SubTaskNotFound);

        if (_currentUser.Role is RoleNames.MP or RoleNames.Admin)
            return Result.Success();

        if (_currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager
            && assigneeId.Value == _currentUser.UserId)
            return Result.Success();

        return Result.Failure(Error.SubTaskAccessDenied);
    }

    // SubTask загрузка: только администратор (файлы подзадачи прикрепляет лишь он).
    private async Task<Result> CheckSubTaskUploadAsync(Guid subTaskId, CancellationToken ct)
    {
        var exists = await _context.SubTasks.AsNoTracking()
            .AnyAsync(st => st.Id == subTaskId, ct);

        if (!exists)
            return Result.Failure(Error.SubTaskNotFound);

        return _currentUser.Role == RoleNames.Admin
            ? Result.Success()
            : Result.Failure(Error.SubTaskAccessDenied);
    }

    private Result CheckContractOwnerRole(Guid contractOwnerId, Error accessDenied)
    {
        if (_currentUser.Role is RoleNames.MP or RoleNames.Admin)
            return Result.Success();

        if (_currentUser.Role == RoleNames.RP && contractOwnerId == _currentUser.UserId)
            return Result.Success();

        return Result.Failure(accessDenied);
    }
}
