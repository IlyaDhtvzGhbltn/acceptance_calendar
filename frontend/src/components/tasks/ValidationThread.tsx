import { Timeline, Card, Button, Space, Tag, Typography, Spin, Empty, App } from 'antd';
import { CheckOutlined, CloseOutlined, PaperClipOutlined } from '@ant-design/icons';
import { useAuthStore } from '../../stores/authStore';
import { useValidationThread } from '../../hooks/useTasks';
import { downloadFile } from '../../utils/downloadFile';
import { formatMoscowDateTime } from '../../utils/dateUtils';
import { tintedTagStyle } from '../../theme/statusTag';
import { status as palette } from '../../theme/tokens';
import type {
  AttachmentDto,
  TaskDetailDto,
  ValidationRoundDto,
  ValidationRoundEventDto,
} from '../../api/types';
import ValidationActionButtons from './ValidationActionButtons';

const { Text, Title } = Typography;

interface ValidationThreadProps {
  task: TaskDetailDto;
  onRefresh: () => void;
}

function AttachmentLinks({ attachments }: { attachments: AttachmentDto[] }) {
  const { message } = App.useApp();
  if (attachments.length === 0) return null;
  return (
    <Space wrap size={[8, 4]} style={{ marginTop: 4 }}>
      {attachments.map((a) => (
        <Button
          key={a.id}
          type="link"
          size="small"
          icon={<PaperClipOutlined />}
          style={{ padding: 0 }}
          onClick={async () => {
            try {
              await downloadFile(a.id, a.originalName);
            } catch {
              message.error('Ошибка скачивания файла');
            }
          }}
        >
          {a.originalName}
        </Button>
      ))}
    </Space>
  );
}

function EventBlock({ event }: { event: ValidationRoundEventDto }) {
  return (
    <div>
      <Space size="small">
        <Text strong>{event.actorName}</Text>
        <Tag>{event.actorRole}</Tag>
        <Text type="secondary" style={{ fontSize: 12 }}>
          {formatMoscowDateTime(event.createdAt)}
        </Text>
      </Space>
      {event.comment && (
        <div style={{ marginTop: 2 }}>
          <Text>{event.comment}</Text>
        </div>
      )}
      <AttachmentLinks attachments={event.attachments} />
    </div>
  );
}

// Вкладка «Валидация»: тред кругов согласования РП↔МП. Действия (Согласовать/Отклонить/
// Переотправить) переиспользуют существующие модалки. После Approved — read-only архив.
export default function ValidationThread({ task, onRefresh }: ValidationThreadProps) {
  const user = useAuthStore((s) => s.user);
  const { data, isLoading } = useValidationThread(task.id);

  if (isLoading) {
    return <Spin />;
  }

  const thread = data?.data;
  if (!thread || thread.rounds.length === 0) {
    return <Empty description="Нет кругов согласования" />;
  }

  const isMpOrAdmin = user?.role === 'MP' || user?.role === 'Admin';
  const isRpOwner = user?.role === 'RP' && user.id === task.contractOwnerId;
  const { status } = task;

  const canApproveOrReject = isMpOrAdmin && status === 'PendingValidation';
  const canResubmit = isRpOwner && status === 'ValidationRejected';

  const decisionTag = (event: ValidationRoundEventDto) =>
    event.kind === 'Approval' ? (
      <Tag icon={<CheckOutlined />} style={tintedTagStyle(palette.green)}>
        Согласовано
      </Tag>
    ) : (
      <Tag icon={<CloseOutlined />} style={tintedTagStyle(palette.red)}>
        Отклонено
      </Tag>
    );

  // Новые круги сверху, старые снизу (reverse не мутирует исходный массив).
  const timelineItems = [...thread.rounds].reverse().map((round: ValidationRoundDto) => ({
    key: round.roundNumber,
    color: round.decision ? (round.decision.kind === 'Approval' ? 'green' : 'red') : 'blue',
    children: (
      <Card size="small" style={{ marginBottom: 8 }}>
        <Title level={5} style={{ marginTop: 0 }}>
          Круг согласования №{round.roundNumber}
        </Title>
        <div style={{ marginBottom: round.decision ? 12 : 0 }}>
          <Text type="secondary">Подача РП</Text>
          <EventBlock event={round.submission} />
        </div>
        {round.decision ? (
          <div>
            <div style={{ marginBottom: 2 }}>{decisionTag(round.decision)}</div>
            <EventBlock event={round.decision} />
          </div>
        ) : (
          <Text type="secondary">Ожидает решения менеджера</Text>
        )}
      </Card>
    ),
  }));

  return (
    <div>
      {thread.isArchived ? (
        <Tag style={{ marginBottom: 16 }}>Валидация пройдена — архив</Tag>
      ) : (
        (canApproveOrReject || canResubmit) && (
          <Space style={{ marginBottom: 16 }} wrap>
            <ValidationActionButtons task={task} onRefresh={onRefresh} />
          </Space>
        )
      )}

      <Timeline items={timelineItems} />
    </div>
  );
}
