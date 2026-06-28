import { useMemo } from 'react';
import { Tooltip, Typography, Tag, theme } from 'antd';
import dayjs from 'dayjs';
import type { SubTaskDto } from '../../../api/types';
import {
  subTaskRoleLabels,
  subTaskStatusLabels,
  subTaskSeverityLabels,
  subTaskStatusColors,
} from '../../../constants/labels';
import { status } from '../../../theme/tokens';
import { slotColors } from '../../calendar/calendarEvents';
import { useNonWorkingDays } from '../../../hooks/useCalendar';
import { formatDate } from '../../../utils/dateUtils';
import { buildGanttLayout, type GanttBar } from './buildGanttLayout';

const { Text } = Typography;

const ROW_H = 26;
const LANE_GAP = 6;
const LABEL_W = 150;
const BAR_H = 18;
const DIAMOND = 10;
const AXIS_H = 18;

const OVERDUE_FILL = status.red;

interface Props {
  subTasks: SubTaskDto[];
  plannedStartDate: string | null;
  plannedEndDate: string | null;
  today: string;
}

export default function SubTaskGantt({ subTasks, plannedStartDate, plannedEndDate, today }: Props) {
  const { token } = theme.useToken();
  const layout = useMemo(
    () => buildGanttLayout(subTasks, plannedStartDate, plannedEndDate, today),
    [subTasks, plannedStartDate, plannedEndDate, today],
  );
  // Слоты тянем от фактического начала оси (она расширяется под даты вне окна задачи),
  // иначе хвосты оси остались бы без заливки нерабочих дней.
  const { nonWorkingDays } = useNonWorkingDays(layout?.axisStart ?? plannedStartDate ?? undefined);
  if (!layout) return null;

  const { lanes, axisStart, axisEnd, totalDays, todayPct } = layout;
  const dayWidthPct = 100 / totalDays;

  const shadedDays: number[] = [];
  for (let i = 0; i < totalDays; i += 1) {
    if (nonWorkingDays.has(dayjs(axisStart).add(i, 'day').format('YYYY-MM-DD'))) shadedDays.push(i);
  }

  return (
    <div style={{ marginBottom: 16 }}>
      <Text strong>Календарный план</Text>
      <div style={{ display: 'flex', marginTop: 8 }}>
        <div style={{ width: LABEL_W, flexShrink: 0 }}>
          <div style={{ height: AXIS_H }} />
          {lanes.map((lane) => (
            <div
              key={lane.role}
              style={{
                height: lane.subRowCount * ROW_H,
                marginBottom: LANE_GAP,
                display: 'flex',
                alignItems: 'center',
              }}
            >
              <Tag style={{ marginRight: 0 }}>{subTaskRoleLabels[lane.role] || lane.role}</Tag>
            </div>
          ))}
        </div>

        <div style={{ position: 'relative', flex: 1, borderLeft: `1px solid ${token.colorSplit}` }}>
          <div style={{ height: AXIS_H, position: 'relative', fontSize: 11, color: token.colorTextTertiary }}>
            <span style={{ position: 'absolute', left: 2 }}>{formatDate(axisStart)}</span>
            <span style={{ position: 'absolute', right: 0 }}>{formatDate(axisEnd)}</span>
          </div>

          <div style={{ position: 'relative' }}>
            {shadedDays.map((i) => (
              <div
                key={i}
                style={{
                  position: 'absolute',
                  top: 0,
                  bottom: 0,
                  left: `${i * dayWidthPct}%`,
                  width: `${dayWidthPct}%`,
                  background: slotColors.Weekend,
                  pointerEvents: 'none',
                }}
              />
            ))}

            {lanes.map((lane) => (
              <div
                key={lane.role}
                style={{ position: 'relative', height: lane.subRowCount * ROW_H, marginBottom: LANE_GAP }}
              >
                {lane.bars.map((bar) => (
                  <GanttBarView key={bar.id} bar={bar} />
                ))}
              </div>
            ))}

            {todayPct != null && (
              <div
                style={{
                  position: 'absolute',
                  top: 0,
                  bottom: 0,
                  left: `${todayPct}%`,
                  borderLeft: `1.5px dashed ${token.colorTextTertiary}`,
                  pointerEvents: 'none',
                }}
              >
                <span style={{ position: 'absolute', top: -1, left: 3, fontSize: 10, color: token.colorTextTertiary }}>
                  сегодня
                </span>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

function GanttBarView({ bar }: { bar: GanttBar }) {
  const fill = bar.overdue ? OVERDUE_FILL : subTaskStatusColors[bar.status] || status.neutral;
  const tip = (
    <div style={{ fontSize: 12 }}>
      <div>
        <strong>{bar.title}</strong>
      </div>
      <div>Исполнитель: {bar.assigneeName}</div>
      <div>
        {bar.startDate
          ? `${formatDate(bar.startDate)} – ${formatDate(bar.deadline)}`
          : `Срок: ${formatDate(bar.deadline)}`}
      </div>
      <div>Статус: {subTaskStatusLabels[bar.status] || bar.status}</div>
      {bar.overdue && <div style={{ color: OVERDUE_FILL }}>Просрочено</div>}
      {bar.severity && <div>{subTaskSeverityLabels[bar.severity] || bar.severity}</div>}
    </div>
  );

  if (bar.kind === 'milestone') {
    return (
      <Tooltip title={tip}>
        <div
          style={{
            position: 'absolute',
            top: bar.subRow * ROW_H + (ROW_H - DIAMOND) / 2,
            left: `${bar.leftPct}%`,
            width: DIAMOND,
            height: DIAMOND,
            background: fill,
            transform: 'translateX(-50%) rotate(45deg)',
            cursor: 'default',
          }}
        />
      </Tooltip>
    );
  }

  return (
    <Tooltip title={tip}>
      <div
        style={{
          position: 'absolute',
          top: bar.subRow * ROW_H + (ROW_H - BAR_H) / 2,
          left: `${bar.leftPct}%`,
          width: `${bar.widthPct}%`,
          minWidth: 6,
          height: BAR_H,
          background: fill,
          borderRadius: 3,
          color: '#fff',
          fontSize: 11,
          lineHeight: `${BAR_H}px`,
          padding: '0 6px',
          overflow: 'hidden',
          whiteSpace: 'nowrap',
          textOverflow: 'ellipsis',
          cursor: 'default',
        }}
      >
        {bar.assigneeName}
      </div>
    </Tooltip>
  );
}
