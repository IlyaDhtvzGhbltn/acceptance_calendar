namespace AcceptanceSystem.Application.Features.Attachments.Common;

public sealed record AttachmentDto(
    Guid Id,
    string OwnerType,
    Guid OwnerId,
    string? Kind,
    int? Version,
    string OriginalName,
    long SizeBytes,
    string UploadedByName,
    DateTime UploadedAt)
{
    // Тип документа задачи из справочника комплектности (null — этап/подзадача или свободный файл).
    public Guid? DocumentTypeId { get; init; }
    public string? DocumentTypeName { get; init; }

    // Заполняются только проекцией файлов задачи (ProjectTaskFilesAsync): роль загрузившего
    // (группа «Документы РП»/«Файлы менеджера»), номер круга согласования и версия документа
    // в своей группе (сквозной счётчик по типу/имени; IsLatestVersion — актуальная версия).
    public string? UploaderRole { get; init; }
    public int? IterationNumber { get; init; }
    public int? RoundVersion { get; init; }
    public bool IsLatestVersion { get; init; }

    // Позиция задачи-источника в цепочке доработок (ProjectTaskChainFilesAsync и дерево файлов ГК):
    // 0 — исходная приёмка, 1+ — круг доработки; ReworkLabel — человекочитаемая метка.
    public int? ReworkNumber { get; init; }
    public string? ReworkLabel { get; init; }
}
