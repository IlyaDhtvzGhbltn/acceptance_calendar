import type {
  AttachmentDto,
  ContractFilesTreeDto,
  StageFilesNodeDto,
  TaskFilesNodeDto,
} from '../../api/types';
import { subTaskRoleLabels } from '../../constants/labels';

// Узел дерева файлов ГК (чистая модель, без React). Компонент маппит его в Ant TreeDataNode,
// навешивая на листья-файлы (fileId) кнопку скачивания.
export interface FileTreeNode {
  key: string;
  title: string;
  fileId?: string;
  fileName?: string;
  children?: FileTreeNode[];
}

function fileLeaf(file: AttachmentDto): FileTreeNode {
  const parts = [file.originalName];
  if (file.documentTypeName) parts.push(file.documentTypeName);
  if ((file.roundVersion ?? 1) > 1) parts.push(`v${file.roundVersion}`);
  return {
    key: `file:${file.id}`,
    title: parts.join(' · '),
    fileId: file.id,
    fileName: file.originalName,
  };
}

function buildTaskNode(task: TaskFilesNodeDto): FileTreeNode {
  const children: FileTreeNode[] = task.taskFiles.map(fileLeaf);

  for (const sub of task.subTaskFiles) {
    if (sub.files.length === 0) continue;
    const role = subTaskRoleLabels[sub.role] ?? sub.role;
    children.push({
      key: `subtask:${sub.subTaskId}`,
      title: `Подзадача: ${role} — ${sub.assigneeName}`,
      children: sub.files.map(fileLeaf),
    });
  }

  return { key: `task:${task.taskId}`, title: task.reworkLabel, children };
}

// Задачи без файлов (и без файлов в подзадачах) не показываем — иначе дерево
// засоряется пустыми узлами «Исходная приёмка»/«Доработка N».
const hasContent = (node: FileTreeNode): boolean => (node.children?.length ?? 0) > 0;

function buildStageNode(stage: StageFilesNodeDto): FileTreeNode {
  const children: FileTreeNode[] = [];

  if (stage.stageDocuments.length > 0) {
    children.push({
      key: `stagedocs:${stage.stageId}`,
      title: 'Документы этапа',
      children: stage.stageDocuments.map(fileLeaf),
    });
  }

  // Одна цепочка — задачи напрямую под этапом; несколько — каждую оборачиваем в «Заявка N».
  if (stage.chains.length === 1) {
    children.push(...stage.chains[0].tasks.map(buildTaskNode).filter(hasContent));
  } else {
    stage.chains.forEach((chain, index) => {
      const tasks = chain.tasks.map(buildTaskNode).filter(hasContent);
      if (tasks.length === 0) return;
      children.push({
        key: `chain:${chain.rootTaskId}`,
        title: `Заявка ${index + 1}`,
        children: tasks,
      });
    });
  }

  return {
    key: `stage:${stage.stageId}`,
    title: `${stage.orderNumber}. ${stage.name}`,
    children,
  };
}

// Дерево файлов ГК для вкладки «Файлы»: Этап → (документы этапа + Исходная/Доработка N) →
// файлы задачи + файлы подзадач.
export function buildContractFilesTree(tree: ContractFilesTreeDto): FileTreeNode[] {
  return tree.stages.map(buildStageNode);
}
