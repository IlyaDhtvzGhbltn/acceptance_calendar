namespace AcceptanceSystem.Application.Common.Interfaces;

// Каскадный soft-delete вручную: SoftDeleteInterceptor переводит DELETE→Modified, поэтому
// FK-каскад БД не срабатывает и детей надо гасить явно. Гасим только разметку DeletedAt
// (через Remove → интерцептор), статусы не трогаем. Сам корень удаляет вызывающий хендлер.
public interface ICascadeDeleteService
{
    // Дети этапов: задачи → подзадачи → связи раздачи → вложения (этапа/задач/подзадач).
    Task DeleteStageChildrenAsync(IReadOnlyCollection<Guid> stageIds, CancellationToken ct);

    // Дети задач: подзадачи → связи раздачи → вложения (задач/подзадач).
    Task DeleteTaskChildrenAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken ct);

    // Связи раздачи файла по подзадачам (висят на удаляемом вложении).
    Task DeleteAttachmentLinksAsync(IReadOnlyCollection<Guid> attachmentIds, CancellationToken ct);
}
