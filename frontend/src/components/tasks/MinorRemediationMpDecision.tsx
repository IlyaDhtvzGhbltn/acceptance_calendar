import { useState } from 'react';
import { Alert, Button, Space, App } from 'antd';
import { useDecideMinorRemediation } from '../../hooks/useSubTasks';
import { getApiErrorMessage } from '../../utils/apiError';
import { remediationStateLabels, remediationStateTones } from '../../constants/labels';
import StatusTag from '../common/StatusTag';
import MinorRemediationRejectModal from './MinorRemediationRejectModal';
import type { SubTaskDto } from '../../api/types';

interface MinorRemediationMpDecisionProps {
  subTask: SubTaskDto;
  canDecide: boolean;
  onSuccess: () => void;
}

// Приёмка-с-замечаниями: МП/Админ выносит финальное решение по устранению (после исполнителя).
// Приёмка закрывает замечание (и, возможно, ГК); отклонение возвращает РП на новый круг.
export default function MinorRemediationMpDecision({
  subTask,
  canDecide,
  onSuccess,
}: MinorRemediationMpDecisionProps) {
  const { message } = App.useApp();
  const decide = useDecideMinorRemediation();
  const [rejectOpen, setRejectOpen] = useState(false);
  const state = subTask.remediationState;

  if (!state || subTask.severity !== 'Minor') return null;

  const handleAccept = async () => {
    try {
      await decide.mutateAsync({ id: subTask.id, data: { isAccepted: true } });
      message.success('Устранение принято');
      onSuccess();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка приёмки устранения'));
    }
  };

  return (
    <Space orientation="vertical" size={4} style={{ width: '100%' }}>
      <StatusTag tone={remediationStateTones[state]} label={remediationStateLabels[state] ?? state} />
      {state === 'Accepted' && subTask.remediationDecidedByName && (
        <Alert type="success" showIcon message={`Принято: ${subTask.remediationDecidedByName}`} />
      )}
      {state === 'Resolved' && canDecide && (
        <Space>
          <Button type="primary" size="small" onClick={handleAccept} loading={decide.isPending}>
            Принять устранение
          </Button>
          <Button danger size="small" onClick={() => setRejectOpen(true)}>
            Отклонить
          </Button>
        </Space>
      )}
      {/* После успешного отклонения данные обновит инвалидация хука useDecideMinorRemediation;
          onClose лишь закрывает окно (в т.ч. при отмене) — без лишнего refetch. */}
      <MinorRemediationRejectModal
        open={rejectOpen}
        subTaskId={subTask.id}
        onClose={() => setRejectOpen(false)}
      />
    </Space>
  );
}
