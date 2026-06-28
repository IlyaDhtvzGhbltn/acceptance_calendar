import { Alert, Button, Space, App } from 'antd';
import { useConfirmMinorResolved } from '../../hooks/useSubTasks';
import { getApiErrorMessage } from '../../utils/apiError';
import { remediationStateLabels, remediationStateTones } from '../../constants/labels';
import StatusTag from '../common/StatusTag';
import type { SubTaskDto } from '../../api/types';

interface MinorRemediationConfirmProps {
  subTask: SubTaskDto;
  canConfirm: boolean;
  onSuccess: () => void;
}

// Приёмка-с-замечаниями: исполнитель-автор видит ответ РП и подтверждает устранение.
export default function MinorRemediationConfirm({
  subTask,
  canConfirm,
  onSuccess,
}: MinorRemediationConfirmProps) {
  const { message } = App.useApp();
  const confirm = useConfirmMinorResolved();
  const state = subTask.remediationState;

  if (!state || subTask.severity !== 'Minor') return null;

  const handleConfirm = async () => {
    try {
      await confirm.mutateAsync(subTask.id);
      message.success('Устранение подтверждено');
      onSuccess();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка подтверждения'));
    }
  };

  return (
    <Space orientation="vertical" size={4} style={{ width: '100%' }}>
      <StatusTag tone={remediationStateTones[state]} label={remediationStateLabels[state] ?? state} />
      {subTask.remediationResponse && (
        <Alert type="info" showIcon message="Ответ РП" description={subTask.remediationResponse} />
      )}
      {state === 'AnsweredByRp' && canConfirm && (
        <Button type="primary" size="small" onClick={handleConfirm} loading={confirm.isPending}>
          Подтвердить устранение
        </Button>
      )}
    </Space>
  );
}
