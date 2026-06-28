import { Modal, Alert, Button, Typography, Space } from 'antd';
import { DownloadOutlined } from '@ant-design/icons';
import AttachmentsPanel from '../attachments/AttachmentsPanel';
import SubTaskDecisionForm from './SubTaskDecisionForm';
import type { SubTaskDto } from '../../api/types';

const { Text } = Typography;

interface SubTaskDecisionModalProps {
  open: boolean;
  subTask: SubTaskDto | null;
  onClose: () => void;
  onDownloadLinked: (id: string, name: string) => void;
}

// Решение исполнителя по своей Pending-подзадаче с контекстом (причина доработки + read-only файлы).
// Открывается только для своей подзадачи (onRow в TaskCardPage), поэтому прав на файлы не проверяем.
// Кнопка отправки внутри SubTaskDecisionForm → footer скрыт; destroyOnHidden сбрасывает state формы.
export default function SubTaskDecisionModal({
  open,
  subTask,
  onClose,
  onDownloadLinked,
}: SubTaskDecisionModalProps) {
  return (
    <Modal
      title="Решение по подзадаче"
      open={open}
      onCancel={onClose}
      footer={null}
      destroyOnHidden
      width={640}
    >
      {subTask && (
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <Text strong>{subTask.title}</Text>

          {subTask.previousComment && (
            <Alert
              type="warning"
              showIcon
              message="Причина доработки"
              description={subTask.previousComment}
            />
          )}

          {subTask.attachments.length > 0 && (
            <div>
              <Text strong>Файлы задачи (назначенные)</Text>
              <div style={{ marginTop: 4 }}>
                {subTask.attachments.map((a) => (
                  <Button
                    key={a.id}
                    type="link"
                    size="small"
                    icon={<DownloadOutlined />}
                    onClick={() => onDownloadLinked(a.id, a.originalName)}
                  >
                    {a.originalName}
                  </Button>
                ))}
              </div>
            </div>
          )}

          <div>
            <Text strong>Файлы подзадачи</Text>
            <AttachmentsPanel
              ownerType="SubTask"
              ownerId={subTask.id}
              withKind={false}
              canUpload={false}
              canDelete={false}
            />
          </div>

          <SubTaskDecisionForm subTask={subTask} onSuccess={onClose} />
        </Space>
      )}
    </Modal>
  );
}
