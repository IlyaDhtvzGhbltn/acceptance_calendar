import { Card, Tag, Typography, Tooltip } from 'antd';
import {
  ClockCircleFilled,
  CheckCircleFilled,
  ExclamationCircleFilled,
  MinusCircleFilled,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import {
  subTaskRoleLabels,
  subTaskStatusLabels,
  taskStatusColors,
  subTaskStatusColors,
} from '../../constants/labels';
import { status as palette, neutral } from '../../theme/tokens';
import { tintedTagStyle } from '../../theme/statusTag';
import { formatDate } from '../../utils/dateUtils';
import type { TaskBoardItemDto } from '../../api/types';

const { Text } = Typography;

interface TaskBoardCardProps {
  task: TaskBoardItemDto;
  currentUserId: string | undefined;
  isExecutor: boolean;
}

// Статус подзадачи кодируется формой иконки (не только цветом — для дальтоников),
// полное название — в тултипе.
const subTaskStatusIcons: Record<string, typeof ClockCircleFilled> = {
  Pending: ClockCircleFilled,
  Approved: CheckCircleFilled,
  HasComments: ExclamationCircleFilled,
};

function SubTaskStatusIcon({ status }: { status: string }) {
  const Icon = subTaskStatusIcons[status] ?? MinusCircleFilled;
  return (
    <Tooltip title={subTaskStatusLabels[status] ?? status}>
      <Icon style={{ color: subTaskStatusColors[status] ?? palette.neutral, fontSize: 13, flexShrink: 0 }} />
    </Tooltip>
  );
}

export default function TaskBoardCard({ task, currentUserId, isExecutor }: TaskBoardCardProps) {
  const navigate = useNavigate();
  const borderColor = taskStatusColors[task.status] ?? palette.neutral;

  const titleText = `${task.contractNumber} / ${task.systemName}`;
  const datesText = task.plannedStartDate
    ? `${formatDate(task.plannedStartDate)}–${formatDate(task.plannedEndDate)}`
    : 'даты не назначены';
  const subtitleText = `${task.stageName} · ${datesText}`;

  return (
    <Card
      size="small"
      hoverable
      style={{ cursor: 'pointer', borderLeft: `3px solid ${borderColor}` }}
      onClick={() => navigate(`/tasks/${task.id}`)}
    >
      <Text strong ellipsis={{ tooltip: titleText }} style={{ display: 'block', fontSize: 13 }}>
        {titleText}
      </Text>
      <Text
        type="secondary"
        ellipsis={{ tooltip: subtitleText }}
        style={{ display: 'block', fontSize: 12 }}
      >
        {subtitleText}
      </Text>

      {task.subTasks.length > 0 && (
        <>
          <div style={{ borderTop: `1px solid ${neutral.borderSoft}`, margin: '8px 0' }} />
          {task.subTasks.map((st) => {
            const dimmed = isExecutor && st.assigneeId !== currentUserId;
            const roleText = `${subTaskRoleLabels[st.role] ?? st.role} (${st.assigneeName})`;
            return (
              <div key={st.id} style={{ opacity: dimmed ? 0.5 : 1, marginBottom: 2 }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                  <SubTaskStatusIcon status={st.status} />
                  <Text ellipsis={{ tooltip: roleText }} style={{ fontSize: 12, flex: 1, minWidth: 0 }}>
                    {roleText}
                  </Text>
                </div>
                {st.comment && (
                  <Text
                    type="secondary"
                    italic
                    ellipsis={{ tooltip: st.comment }}
                    style={{ display: 'block', fontSize: 11, marginLeft: 19 }}
                  >
                    &laquo;{st.comment}&raquo;
                  </Text>
                )}
              </div>
            );
          })}
        </>
      )}

      {task.parentTaskId && (
        <>
          <div style={{ borderTop: `1px solid ${neutral.borderSoft}`, margin: '8px 0 4px' }} />
          <Tag style={{ ...tintedTagStyle(palette.orange), fontSize: 11 }}>
            Доработка
          </Tag>
        </>
      )}
    </Card>
  );
}
