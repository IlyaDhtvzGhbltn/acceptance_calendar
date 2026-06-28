import { useState } from 'react';
import { Modal, Radio, Input, Alert, Space, App } from 'antd';
import { useMakePsiDecision } from '../../hooks/useSubTasks';
import { getApiErrorMessage } from '../../utils/apiError';
import { subTaskSeverityLabels } from '../../constants/labels';
import type { SubTaskSeverity } from '../../api/types';

interface PsiDecisionModalProps {
  open: boolean;
  psiSubTaskId: string;
  onClose: () => void;
}

export default function PsiDecisionModal({ open, psiSubTaskId, onClose }: PsiDecisionModalProps) {
  const { message } = App.useApp();
  const [isApproved, setIsApproved] = useState<boolean | null>(null);
  const [comment, setComment] = useState('');
  const [severity, setSeverity] = useState<SubTaskSeverity | null>(null);
  const [recordLink, setRecordLink] = useState('');
  const makePsiDecision = useMakePsiDecision();

  // Сброс полей при закрытии (а не в эффекте на open) — следующее открытие чистое.
  const resetAndClose = () => {
    setIsApproved(null);
    setComment('');
    setSeverity(null);
    setRecordLink('');
    onClose();
  };

  const handleOk = async () => {
    if (isApproved === null) {
      message.warning('Выберите решение');
      return;
    }
    if (!isApproved && !comment.trim()) {
      message.warning('Укажите замечание');
      return;
    }
    if (!isApproved && severity === null) {
      message.warning('Укажите критичность замечания');
      return;
    }

    try {
      await makePsiDecision.mutateAsync({
        id: psiSubTaskId,
        data: {
          isApproved,
          comment: comment.trim() || null,
          severity: isApproved ? null : severity,
          recordLink: recordLink.trim() || null,
        },
      });
      message.success(isApproved ? 'ПСИ завершено, этап принят' : 'Замечание по ПСИ отправлено');
      resetAndClose();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка отправки решения по ПСИ'));
    }
  };

  return (
    <Modal
      title="Решение по ПСИ"
      open={open}
      onOk={handleOk}
      onCancel={resetAndClose}
      confirmLoading={makePsiDecision.isPending}
      okText="Отправить"
      cancelText="Отмена"
      destroyOnHidden
    >
      <Space orientation="vertical" size="middle" style={{ width: '100%' }}>
        <Radio.Group value={isApproved} onChange={(e) => setIsApproved(e.target.value)}>
          <Radio value={true}>Без замечаний (этап принят)</Radio>
          <Radio value={false}>Есть замечание</Radio>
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
            {severity === 'Critical' && (
              <Alert type="warning" showIcon message="Критичное замечание → повторное ПСИ (допоказ)" />
            )}
            {severity === 'Minor' && (
              <Alert type="info" showIcon message="Мелкое замечание → этап принят, замечание на устранение" />
            )}
            <Input.TextArea
              rows={3}
              value={comment}
              onChange={(e) => setComment(e.target.value)}
              placeholder="Опишите замечание по итогам ПСИ..."
              maxLength={2000}
            />
          </>
        )}

        <Input
          value={recordLink}
          onChange={(e) => setRecordLink(e.target.value)}
          placeholder="Ссылка на запись ПСИ (необязательно)"
          maxLength={2000}
        />
      </Space>
    </Modal>
  );
}
