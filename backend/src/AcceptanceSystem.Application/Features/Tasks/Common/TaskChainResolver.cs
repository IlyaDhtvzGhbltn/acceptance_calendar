namespace AcceptanceSystem.Application.Features.Tasks.Common;

// Метка позиции задачи в цепочке доработок (задачи одного RootTaskId, упорядоченные по CreatedAt):
// 0 — исходная приёмка, далее круги доработки. Единый источник нумерации «Доработка N» для ленты
// файлов задачи (ProjectTaskChainFilesAsync) и вкладки «Файлы» ГК.
internal static class TaskChainResolver
{
    internal static string ReworkLabel(int index) =>
        index <= 0 ? "Исходная приёмка" : $"Доработка {index}";
}
