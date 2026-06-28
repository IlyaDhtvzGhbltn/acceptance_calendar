import { useDecideMinorRemediation } from '../../hooks/useSubTasks';
import TaskRoundActionModal from './TaskRoundActionModal';

interface MinorRemediationRejectModalProps {
  open: boolean;
  subTaskId: string;
  onClose: () => void;
}

// Отклонение устранения мелкого замечания МП/Админом: причина + опц. файлы.
// Переиспользует окно круга согласования, но владелец файлов — подзадача.
export default function MinorRemediationRejectModal({ open, subTaskId, onClose }: MinorRemediationRejectModalProps) {
  const decide = useDecideMinorRemediation();

  return (
    <TaskRoundActionModal
      open={open}
      taskId={subTaskId}
      ownerType="SubTask"
      title="Отклонить устранение"
      commentLabel="Причина отклонения"
      commentPlaceholder="Опишите, что не так с устранением..."
      okText="Отклонить"
      danger
      successMessage="Устранение отклонено"
      errorMessage="Ошибка отклонения устранения"
      submitting={decide.isPending}
      submit={(id, comment, attachmentIds) =>
        decide.mutateAsync({ id, data: { isAccepted: false, rejectionReason: comment, attachmentIds } })}
      onClose={onClose}
    />
  );
}
