using AcceptanceSystem.Application.Features.Attachments.Common;

namespace AcceptanceSystem.Application.Features.Contracts.Common;

// Дерево файлов ГК для вкладки «Файлы»: Этап → (документы этапа + цепочки доработок) →
// задачи (Исходная приёмка/Доработка N) → файлы задачи + файлы подзадач.
public sealed record ContractFilesTreeDto(
    Guid ContractId,
    IReadOnlyList<StageFilesNodeDto> Stages);

public sealed record StageFilesNodeDto(
    Guid StageId,
    int OrderNumber,
    string Name,
    IReadOnlyList<AttachmentDto> StageDocuments,
    IReadOnlyList<TaskChainNodeDto> Chains);

public sealed record TaskChainNodeDto(
    Guid RootTaskId,
    IReadOnlyList<TaskFilesNodeDto> Tasks);

public sealed record TaskFilesNodeDto(
    Guid TaskId,
    int ReworkNumber,
    string ReworkLabel,
    string Status,
    IReadOnlyList<AttachmentDto> TaskFiles,
    IReadOnlyList<SubTaskFilesNodeDto> SubTaskFiles);

public sealed record SubTaskFilesNodeDto(
    Guid SubTaskId,
    string Role,
    string AssigneeName,
    IReadOnlyList<AttachmentDto> Files);
