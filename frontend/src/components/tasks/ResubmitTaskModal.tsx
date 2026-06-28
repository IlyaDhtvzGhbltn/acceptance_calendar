import { useResubmitTask } from '../../hooks/useTasks';
import TaskRoundActionModal from './TaskRoundActionModal';

interface ResubmitTaskModalProps {
  open: boolean;
  taskId: string;
  contractKind?: string;
  onClose: () => void;
}

export default function ResubmitTaskModal({ open, taskId, contractKind, onClose }: ResubmitTaskModalProps) {
  const resubmitTask = useResubmitTask();

  return (
    <TaskRoundActionModal
      open={open}
      taskId={taskId}
      contractKind={contractKind}
      title="Переотправить задачу"
      commentLabel="Что исправлено"
      commentPlaceholder="Опишите, что исправлено по замечаниям менеджера..."
      okText="Переотправить"
      successMessage="Задача переотправлена"
      errorMessage="Ошибка переотправки задачи"
      submitting={resubmitTask.isPending}
      submit={(id, comment, attachmentIds) =>
        resubmitTask.mutateAsync({ id, data: { comment, attachmentIds } })}
      onClose={onClose}
    />
  );
}
