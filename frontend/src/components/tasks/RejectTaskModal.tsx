import { useRejectTask } from '../../hooks/useTasks';
import TaskRoundActionModal from './TaskRoundActionModal';

interface RejectTaskModalProps {
  open: boolean;
  taskId: string;
  onClose: () => void;
}

export default function RejectTaskModal({ open, taskId, onClose }: RejectTaskModalProps) {
  const rejectTask = useRejectTask();

  return (
    <TaskRoundActionModal
      open={open}
      taskId={taskId}
      title="Отклонить задачу"
      commentLabel="Причина отклонения"
      commentPlaceholder="Опишите причину отклонения..."
      okText="Отклонить"
      danger
      successMessage="Задача отклонена"
      errorMessage="Ошибка отклонения задачи"
      submitting={rejectTask.isPending}
      submit={(id, comment, attachmentIds) =>
        rejectTask.mutateAsync({ id, data: { comment, attachmentIds } })}
      onClose={onClose}
    />
  );
}
