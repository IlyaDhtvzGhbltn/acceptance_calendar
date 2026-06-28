import { useState } from 'react';
import { Radio, Input, Button, Space, App } from 'antd';
import { useMakeDecision } from '../../hooks/useSubTasks';
import { getApiErrorMessage } from '../../utils/apiError';
import { subTaskSeverityLabels } from '../../constants/labels';
import type { SubTaskDto, SubTaskSeverity } from '../../api/types';

interface SubTaskDecisionFormProps {
  subTask: SubTaskDto;
  onSuccess: () => void;
}

export default function SubTaskDecisionForm({ subTask, onSuccess }: SubTaskDecisionFormProps) {
  const { message } = App.useApp();
  const [isApproved, setIsApproved] = useState<boolean | null>(null);
  const [comment, setComment] = useState('');
  const [severity, setSeverity] = useState<SubTaskSeverity | null>(null);
  const makeDecision = useMakeDecision();

  const handleSubmit = async () => {
    if (isApproved === null) {
      message.warning('Выберите решение');
      return;
    }
    if (!isApproved && !comment.trim()) {
      message.warning('Укажите замечания');
      return;
    }
    if (!isApproved && severity === null) {
      message.warning('Укажите критичность замечания');
      return;
    }

    try {
      await makeDecision.mutateAsync({
        id: subTask.id,
        data: {
          isApproved,
          comment: comment.trim() || null,
          severity: isApproved ? null : severity,
        },
      });
      message.success(isApproved ? 'Согласовано' : 'Замечания отправлены');
      onSuccess();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка отправки решения'));
    }
  };

  return (
    <div style={{ padding: '8px 0' }}>
      <Space orientation="vertical" size="small" style={{ width: '100%' }}>
        <Radio.Group
          value={isApproved}
          onChange={(e) => setIsApproved(e.target.value)}
        >
          <Radio value={true}>Согласовано</Radio>
          <Radio value={false}>Есть замечания</Radio>
        </Radio.Group>
        {isApproved === false && (
          <>
            <Radio.Group
              value={severity}
              onChange={(e) => setSeverity(e.target.value)}
              optionType="button"
              buttonStyle="solid"
              size="small"
            >
              <Radio.Button value="Critical">{subTaskSeverityLabels.Critical}</Radio.Button>
              <Radio.Button value="Minor">{subTaskSeverityLabels.Minor}</Radio.Button>
            </Radio.Group>
            <Input.TextArea
              rows={2}
              value={comment}
              onChange={(e) => setComment(e.target.value)}
              placeholder="Опишите замечания..."
              maxLength={2000}
            />
          </>
        )}
        <Button
          type="primary"
          size="small"
          onClick={handleSubmit}
          loading={makeDecision.isPending}
          disabled={isApproved === null}
        >
          Отправить
        </Button>
      </Space>
    </div>
  );
}
