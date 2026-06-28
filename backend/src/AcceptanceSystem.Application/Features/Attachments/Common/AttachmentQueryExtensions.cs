using System.Linq.Expressions;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Attachments.Common;

// Сырая строка файла задачи для версионирования в памяти (ComputeTaskFileVersions).
internal sealed record TaskFileRow(
    Guid Id,
    Guid OwnerId,
    string OriginalName,
    long SizeBytes,
    DateTime CreatedAt,
    Guid? EventId,
    Guid? DocumentTypeId,
    string UploaderName,
    UserRole UploaderRole,
    string? DocumentTypeName);

internal static class AttachmentQueryExtensions
{
    // Проекция розданного подзадаче файла (через M2M-связь SubTaskAttachmentLink) в DTO. Источник —
    // связь, а не Attachment напрямую (у SubTask нет навигации к Attachment). Держим как Expression-ПОЛЕ
    // ради переиспользования в коррелированных подзапросах проекций подзадач: поле как селектор
    // вложенного .Select Npgsql транслирует тем же SQL, что инлайн-лямбда (проверено .ToQueryString()).
    // НЕ заменять на extension-метод вида (l.Attachment).ProjectAttachmentDtos() — вызов метода во
    // вложенной проекции EF не разворачивает → ошибка трансляции (InMemory-тесты её не ловят).
    internal static readonly Expression<Func<SubTaskAttachmentLink, AttachmentDto>> LinkedAttachmentProjection =
        l => new AttachmentDto(
            l.Attachment.Id, l.Attachment.OwnerType.ToString(), l.Attachment.OwnerId,
            l.Attachment.Kind != null ? l.Attachment.Kind.ToString() : null, l.Attachment.Version,
            l.Attachment.OriginalName, l.Attachment.SizeBytes,
            l.Attachment.UploadedBy.FullName, l.Attachment.CreatedAt)
        {
            DocumentTypeId = l.Attachment.DocumentTypeId,
            DocumentTypeName = l.Attachment.DocumentType != null ? l.Attachment.DocumentType.Name : null
        };

    // Базовая проекция вложения в DTO над уже отфильтрованным/отсортированным запросом (ветки чтения
    // отличаются только Where/OrderBy). Версионные поля (UploaderRole/RoundVersion/Rework*) ставит лишь
    // проекция файлов задачи ComputeTaskFileVersions — здесь они дефолтные.
    internal static IQueryable<AttachmentDto> ProjectAttachmentDtos(this IQueryable<Attachment> query) =>
        query.Select(a => new AttachmentDto(
            a.Id, a.OwnerType.ToString(), a.OwnerId,
            a.Kind != null ? a.Kind.ToString() : null, a.Version,
            a.OriginalName, a.SizeBytes,
            a.UploadedBy.FullName, a.CreatedAt)
        {
            DocumentTypeId = a.DocumentTypeId,
            DocumentTypeName = a.DocumentType != null ? a.DocumentType.Name : null
        });

    internal static async Task<AttachmentDto> ProjectAttachmentDtoAsync(
        this IApplicationDbContext context, Guid attachmentId, CancellationToken ct) =>
        await context.Attachments.AsNoTracking()
            .Where(a => a.Id == attachmentId)
            .ProjectAttachmentDtos()
            .FirstAsync(ct);

    internal static async Task<IReadOnlyList<AttachmentDto>> ProjectAttachmentListAsync(
        this IApplicationDbContext context,
        AttachmentOwnerType ownerType, Guid ownerId, CancellationToken ct) =>
        await context.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == ownerType && a.OwnerId == ownerId)
            .OrderBy(a => a.Kind)
            .ThenByDescending(a => a.Version)
            .ThenBy(a => a.CreatedAt)
            .ProjectAttachmentDtos()
            .ToListAsync(ct);

    // Файлы кругов согласования, сгруппированные по событию-вердикту — для треда «Валидация».
    internal static async Task<IReadOnlyDictionary<Guid, IReadOnlyList<AttachmentDto>>>
        ProjectAttachmentsByEventsAsync(
            this IApplicationDbContext context,
            IReadOnlyCollection<Guid> eventIds,
            CancellationToken ct)
    {
        if (eventIds.Count == 0)
            return new Dictionary<Guid, IReadOnlyList<AttachmentDto>>();

        var rows = await context.Attachments.AsNoTracking()
            .Where(a => a.EventId != null && eventIds.Contains(a.EventId.Value))
            .OrderBy(a => a.CreatedAt)
            .Select(a => new
            {
                EventId = a.EventId!.Value,
                Dto = new AttachmentDto(
                    a.Id, a.OwnerType.ToString(), a.OwnerId,
                    a.Kind != null ? a.Kind.ToString() : null, a.Version,
                    a.OriginalName, a.SizeBytes,
                    a.UploadedBy.FullName, a.CreatedAt)
                {
                    DocumentTypeId = a.DocumentTypeId,
                    DocumentTypeName = a.DocumentType != null ? a.DocumentType.Name : null
                }
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.EventId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<AttachmentDto>)g.Select(r => r.Dto).ToList());
    }

    // Файлы задачи для вкладки «Файлы»: с версией и номером круга. Версия — сквозной счётчик внутри
    // группы (роль × тип документа, иначе нормализованное имя файла); номер круга — из карты согласования.
    // Группы РП/менеджер версионируются независимо.
    internal static async Task<IReadOnlyList<AttachmentDto>> ProjectTaskFilesAsync(
        this IApplicationDbContext context, Guid taskId, TaskRoundMap roundMap, CancellationToken ct)
    {
        var rows = await context.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == AttachmentOwnerType.Task && a.OwnerId == taskId)
            .Select(a => new TaskFileRow(
                a.Id, a.OwnerId, a.OriginalName, a.SizeBytes, a.CreatedAt,
                a.EventId, a.DocumentTypeId,
                a.UploadedBy.FullName, a.UploadedBy.Role,
                a.DocumentType != null ? a.DocumentType.Name : null))
            .ToListAsync(ct);

        return ComputeTaskFileVersions(rows, roundMap);
    }

    // Версионирование файлов задачи (чистое, в памяти): группы РП/менеджер нумеруются независимо по
    // ключу (тип документа или нормализованное имя файла, см. AttachmentVersionKey); номер круга — из
    // карты раундов. ThenBy(Id): AuditableEntityInterceptor ставит один UtcNow на SaveChanges (~15 мс
    // на Windows) — у файлов одной пачки CreatedAt совпадает, без вторичного ключа версии «прыгали» бы.
    // Переиспользуется лентой одной задачи и батч-сборкой дерева файлов ГК.
    internal static IReadOnlyList<AttachmentDto> ComputeTaskFileVersions(
        IReadOnlyList<TaskFileRow> rows, TaskRoundMap roundMap)
    {
        var ordered = rows
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Select(r => new
            {
                Row = r,
                Key = (
                    Group: r.UploaderRole == UserRole.RP ? "RP" : "MP",
                    Version: r.DocumentTypeId?.ToString() ?? AttachmentVersionKey.NormalizeFileName(r.OriginalName))
            })
            .ToList();

        var latestIdByKey = ordered
            .GroupBy(x => x.Key)
            .ToDictionary(g => g.Key, g => g.Last().Row.Id);

        var versionByKey = new Dictionary<(string, string), int>();
        var result = new List<AttachmentDto>(ordered.Count);

        foreach (var item in ordered)
        {
            versionByKey.TryGetValue(item.Key, out var version);
            versionByKey[item.Key] = ++version;

            result.Add(new AttachmentDto(
                item.Row.Id, nameof(AttachmentOwnerType.Task), item.Row.OwnerId,
                null, null, item.Row.OriginalName, item.Row.SizeBytes,
                item.Row.UploaderName, item.Row.CreatedAt)
            {
                DocumentTypeId = item.Row.DocumentTypeId,
                DocumentTypeName = item.Row.DocumentTypeName,
                UploaderRole = item.Row.UploaderRole.ToString(),
                IterationNumber = TaskRoundResolver.ResolveAttachmentRound(
                    item.Row.EventId, item.Row.CreatedAt, roundMap),
                RoundVersion = version,
                IsLatestVersion = latestIdByKey[item.Key] == item.Row.Id
            });
        }

        return result;
    }

    // Файлы всей цепочки доработок (по RootTaskId): любой круг видит файлы всех задач цепочки. Для
    // каждой задачи переиспользуется ProjectTaskFilesAsync (версии и круг считаются per-task), сверху —
    // позиция в цепочке (ReworkNumber/ReworkLabel).
    internal static async Task<IReadOnlyList<AttachmentDto>> ProjectTaskChainFilesAsync(
        this IApplicationDbContext context, Guid taskId, CancellationToken ct)
    {
        var rootTaskId = await context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.Id == taskId)
            .Select(t => t.RootTaskId)
            .FirstOrDefaultAsync(ct);

        if (rootTaskId == Guid.Empty)
            return Array.Empty<AttachmentDto>();

        var chainTaskIds = await context.AcceptanceTasks.AsNoTracking()
            .Where(t => t.RootTaskId == rootTaskId && t.Status != TaskStatus.Cancelled)
            .OrderBy(t => t.CreatedAt)
            .Select(t => t.Id)
            .ToListAsync(ct);

        if (chainTaskIds.Count == 0)
            return Array.Empty<AttachmentDto>();

        // Файлы и аудит всей цепочки — двумя батч-запросами (без N+1 по кругам);
        // версии считаются per-task в памяти через ComputeTaskFileVersions.
        var fileRowsByTask = (await context.Attachments.AsNoTracking()
                .Where(a => a.OwnerType == AttachmentOwnerType.Task && chainTaskIds.Contains(a.OwnerId))
                .Select(a => new TaskFileRow(
                    a.Id, a.OwnerId, a.OriginalName, a.SizeBytes, a.CreatedAt,
                    // EventId: roundMap строится из потока событий, точная привязка круга
                    // совпадает с деревом ГК и лентой одной задачи.
                    a.EventId, a.DocumentTypeId,
                    a.UploadedBy.FullName, a.UploadedBy.Role,
                    a.DocumentType != null ? a.DocumentType.Name : null))
                .ToListAsync(ct))
            .GroupBy(r => r.OwnerId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<TaskFileRow>)g.ToList());

        var eventsByTask = (await context.Events.AsNoTracking()
                .Where(r => r.TargetType == EventTarget.Task && chainTaskIds.Contains(r.TaskId!.Value))
                .ToListAsync(ct))
            .GroupBy(r => r.TaskId!.Value)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<AcceptanceEvent>)g.ToList());

        var result = new List<AttachmentDto>();
        for (var index = 0; index < chainTaskIds.Count; index++)
        {
            var chainTaskId = chainTaskIds[index];
            var rows = fileRowsByTask.GetValueOrDefault(chainTaskId, Array.Empty<TaskFileRow>());
            var roundMap = TaskRoundResolver.Resolve(
                eventsByTask.GetValueOrDefault(chainTaskId, Array.Empty<AcceptanceEvent>()));
            var files = ComputeTaskFileVersions(rows, roundMap);

            var label = TaskChainResolver.ReworkLabel(index);
            foreach (var file in files)
                result.Add(file with { ReworkNumber = index, ReworkLabel = label });
        }

        return result;
    }
}
