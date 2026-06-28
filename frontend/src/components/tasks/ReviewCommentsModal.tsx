import { useMemo, useState } from 'react';
import { Modal, Radio, Input, Tag, Typography, Space, Alert, Spin, App } from 'antd';
import { useSubTasksByTask, useReviewComments } from '../../hooks/useSubTasks';
import { subTaskRoleLabels, subTaskSeverityLabels, subTaskSeverityColors } from '../../constants/labels';
import { tintedTagStyle } from '../../theme/statusTag';
import { neutral } from '../../theme/tokens';
import { getApiErrorMessage } from '../../utils/apiError';
import type { CommentVerdict } from '../../api/types';

interface ReviewCommentsModalProps {
  open: boolean;
  taskId: string;
  onClose: () => void;
}

interface VerdictDraft {
  isLegitimate: boolean | null;
  reason: string;
}

export default function ReviewCommentsModal({ open, taskId, onClose }: ReviewCommentsModalProps) {
  const { message } = App.useApp();
  const { data, isLoading } = useSubTasksByTask(open ? taskId : '');
  const reviewComments = useReviewComments();
  const [verdicts, setVerdicts] = useState<Record<string, VerdictDraft>>({});

  const commented = useMemo(
    () => (data?.data ?? []).filter((st) => st.status === 'HasComments'),
    [data],
  );

  // Сброс черновика выполняем при закрытии (а не в эффекте на open) — модалка открывается чистой.
  const handleClose = () => {
    setVerdicts({});
    onClose();
  };

  const setVerdict = (id: string, patch: Partial<VerdictDraft>) =>
    setVerdicts((prev) => {
      const current = prev[id] ?? { isLegitimate: null, reason: '' };
      return { ...prev, [id]: { ...current, ...patch } };
    });

  const handleOk = async () => {
    // Каждое замечание должно получить вердикт; снятие требует обоснования.
    for (const st of commented) {
      const v = verdicts[st.id];
      if (!v || v.isLegitimate === null) {
        message.warning('Вынесите вердикт по каждому замечанию');
        return;
      }
      if (!v.isLegitimate && !v.reason.trim()) {
        message.warning('Укажите обоснование снятия');
        return;
      }
    }

    const payload: CommentVerdict[] = commented.map((st) => ({
      subTaskId: st.id,
      isLegitimate: verdicts[st.id].isLegitimate as boolean,
      dismissalReason: verdicts[st.id].isLegitimate ? null : verdicts[st.id].reason.trim(),
    }));

    try {
      await reviewComments.mutateAsync({ id: taskId, data: { verdicts: payload } });
      message.success('Проверка замечаний завершена');
      handleClose();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка проверки замечаний'));
    }
  };

  return (
    <Modal
      title="Проверка легитимности замечаний"
      open={open}
      onOk={handleOk}
      onCancel={handleClose}
      confirmLoading={reviewComments.isPending}
      okText="Применить"
      cancelText="Отмена"
      width={640}
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 12 }}
        message="Снятое замечание считается согласованным. Останется хотя бы одно критичное — задача уйдёт в круг доработки."
      />
      <Space orientation="vertical" size="middle" style={{ width: '100%' }}>
        {commented.map((st) => {
          const v = verdicts[st.id];
          return (
            <div key={st.id} style={{ border: `1px solid ${neutral.borderSoft}`, borderRadius: 8, padding: 12 }}>
              <Space size="small" wrap>
                <Tag>{subTaskRoleLabels[st.role] ?? st.role}</Tag>
                {st.severity && (
                  <Tag style={tintedTagStyle(subTaskSeverityColors[st.severity])}>
                    {subTaskSeverityLabels[st.severity] ?? st.severity}
                  </Tag>
                )}
                <Typography.Text type="secondary">{st.assigneeName}</Typography.Text>
              </Space>
              <Typography.Paragraph style={{ margin: '8px 0' }}>{st.comment}</Typography.Paragraph>
              <Radio.Group
                value={v?.isLegitimate}
                onChange={(e) => setVerdict(st.id, { isLegitimate: e.target.value })}
                optionType="button"
                buttonStyle="solid"
                size="small"
              >
                <Radio.Button value={true}>Подтвердить</Radio.Button>
                <Radio.Button value={false}>Снять</Radio.Button>
              </Radio.Group>
              {v?.isLegitimate === false && (
                <Input.TextArea
                  style={{ marginTop: 8 }}
                  rows={2}
                  value={v.reason}
                  onChange={(e) => setVerdict(st.id, { reason: e.target.value })}
                  placeholder="Обоснование снятия (обязательно)..."
                  maxLength={2000}
                />
              )}
            </div>
          );
        })}
        {isLoading && <Spin />}
        {!isLoading && commented.length === 0 && (
          <Typography.Text type="secondary">Замечаний нет.</Typography.Text>
        )}
      </Space>
    </Modal>
  );
}
