import { Timeline, Space, Tag, Typography } from 'antd';
import { Link } from 'react-router-dom';
import TaskStatusTag from './TaskStatusTag';
import { taskStatusColors } from '../../constants/labels';
import { status } from '../../theme/tokens';
import { tintedTagStyle } from '../../theme/statusTag';
import { formatDate } from '../../utils/dateUtils';
import type { TaskChainItemDto } from '../../api/types';

const { Text } = Typography;

// Линейная цепочка доработок (Исходная → Доработка N). Текущая задача выделена,
// прочие — ссылки. Кнопка «Отправить на доработку» живёт только на хвосте (см. TaskActions).
export default function TaskChainSteps({ chain }: { chain: TaskChainItemDto[] }) {
  if (chain.length <= 1) return null;

  return (
    <div style={{ marginBottom: 16 }}>
      <Text strong>Цепочка доработок</Text>
      <Timeline
        style={{ marginTop: 8 }}
        items={chain.map((node) => ({
          key: node.taskId,
          color: taskStatusColors[node.status] ?? status.neutral,
          children: (
            <Space direction="vertical" size={0}>
              <Space wrap>
                {node.isCurrent ? (
                  <Text strong>{node.reworkLabel}</Text>
                ) : (
                  <Link to={`/tasks/${node.taskId}`}>{node.reworkLabel}</Link>
                )}
                <TaskStatusTag status={node.status} />
                {node.isCurrent && <Tag style={tintedTagStyle(status.blue)}>текущая</Tag>}
              </Space>
              {node.plannedStartDate && (
                <Text type="secondary" style={{ fontSize: 12 }}>
                  {formatDate(node.plannedStartDate)} — {formatDate(node.plannedEndDate)}
                </Text>
              )}
            </Space>
          ),
        }))}
      />
    </div>
  );
}
