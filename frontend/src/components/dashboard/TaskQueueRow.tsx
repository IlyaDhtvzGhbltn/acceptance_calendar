import { Button, theme } from 'antd';
import type { TaskDto } from '../../api/types';
import { status } from '../../theme/tokens';
import { formatDate, formatSla, type SlaTone } from '../../utils/dateUtils';
import TaskStatusTag from '../tasks/TaskStatusTag';

interface TaskQueueRowProps {
  item: TaskDto;
  onOpen: (id: string) => void;
  showStatus?: boolean;
}

const slaToneColor: Record<SlaTone, string> = {
  overdue: status.red,
  today: status.amber,
  soon: status.green,
};

// Плотная строка задачи для фокусной очереди: № ГК + статус, этап, сроки + SLA, кнопка «Открыть».
export default function TaskQueueRow({ item, onOpen, showStatus = true }: TaskQueueRowProps) {
  const { token } = theme.useToken();
  const open = () => onOpen(item.id);
  const sla = formatSla(item.plannedEndDate);
  const hasDates = item.plannedStartDate || item.plannedEndDate;

  return (
    <div
      onClick={open}
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 14,
        padding: '14px 18px',
        borderBottom: `1px solid ${token.colorSplit}`,
        cursor: 'pointer',
      }}
    >
      <div style={{ flex: 1, minWidth: 0 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 3 }}>
          <span style={{ fontWeight: 600, fontSize: 13 }}>{item.contractNumber}</span>
          {showStatus && <TaskStatusTag status={item.status} />}
        </div>
        <div
          style={{
            fontSize: 13,
            color: token.colorTextDescription,
            whiteSpace: 'nowrap',
            overflow: 'hidden',
            textOverflow: 'ellipsis',
          }}
        >
          {item.stageName}
        </div>
      </div>

      {(hasDates || sla) && (
        <div style={{ textAlign: 'right', flex: 'none' }}>
          {hasDates && (
            <div style={{ fontSize: 12, color: token.colorTextDescription }}>
              {formatDate(item.plannedStartDate)} — {formatDate(item.plannedEndDate)}
            </div>
          )}
          {sla && <div style={{ fontSize: 12, fontWeight: 600, color: slaToneColor[sla.tone] }}>{sla.text}</div>}
        </div>
      )}

      <Button
        type="primary"
        size="small"
        onClick={(e) => {
          e.stopPropagation(); // строка и кнопка ведут в одно место — не навигировать дважды
          open();
        }}
        style={{ flex: 'none' }}
      >
        Открыть
      </Button>
    </div>
  );
}
