import { useState } from 'react';
import { Input, Button, Space, Typography, App } from 'antd';
import { useAnswerMinorComment } from '../../hooks/useSubTasks';
import { getApiErrorMessage } from '../../utils/apiError';
import { remediationStateLabels, remediationStateTones } from '../../constants/labels';
import StatusTag from '../common/StatusTag';

interface MinorRemediationRpFormProps {
  subTaskId: string;
  remediationState: string;
  remediationResponse: string | null;
  canAnswer: boolean;
}

// Приёмка-с-замечаниями: РП отвечает (текст) на мелкое замечание из вкладки «Информация».
export default function MinorRemediationRpForm({
  subTaskId,
  remediationState,
  remediationResponse,
  canAnswer,
}: MinorRemediationRpFormProps) {
  const { message } = App.useApp();
  const [response, setResponse] = useState('');
  const answer = useAnswerMinorComment();
  // Поле ответа доступно только в открытых состояниях; при Resolved (ждёт приёмки МП) и
  // Accepted (принято) РП уже не отвечает.
  const canEditAnswer = remediationState === 'Open' || remediationState === 'AnsweredByRp';

  const handleSubmit = async () => {
    if (!response.trim()) {
      message.warning('Введите ответ');
      return;
    }
    try {
      await answer.mutateAsync({ id: subTaskId, data: { response: response.trim() } });
      message.success('Ответ отправлен');
      setResponse('');
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка отправки ответа'));
    }
  };

  return (
    <div style={{ marginTop: 8 }}>
      <Space orientation="vertical" size={4} style={{ width: '100%' }}>
        <StatusTag tone={remediationStateTones[remediationState]} label={remediationStateLabels[remediationState] ?? remediationState} />
        {remediationResponse && (
          <Typography.Text type="secondary">Ваш ответ: {remediationResponse}</Typography.Text>
        )}
        {canAnswer && canEditAnswer && (
          <>
            <Input.TextArea
              rows={2}
              value={response}
              onChange={(e) => setResponse(e.target.value)}
              placeholder="Опишите, как устранено замечание..."
              maxLength={2000}
            />
            <Button type="primary" size="small" onClick={handleSubmit} loading={answer.isPending}>
              {remediationState === 'AnsweredByRp' ? 'Обновить ответ' : 'Ответить'}
            </Button>
          </>
        )}
      </Space>
    </div>
  );
}
