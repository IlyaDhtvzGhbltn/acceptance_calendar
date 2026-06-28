import dayjs from 'dayjs';
import type { SubTaskDto } from '../../../api/types';

export type GanttBarKind = 'bar' | 'milestone';

export interface GanttBar {
  id: string;
  kind: GanttBarKind;
  leftPct: number;
  widthPct: number;
  subRow: number;
  overdue: boolean;
  status: string;
  severity: string | null;
  assigneeName: string;
  title: string;
  startDate: string | null;
  deadline: string;
}

export interface GanttLane {
  role: string;
  bars: GanttBar[];
  subRowCount: number;
}

export interface GanttLayout {
  lanes: GanttLane[];
  axisStart: string;
  axisEnd: string;
  totalDays: number;
  todayPct: number | null;
}

// Исполнительские роли сверху, ПСИ-валидатор (MP) — снизу. Прочие роли уходят в конец.
const ROLE_ORDER = ['SRE', 'Analyst', 'ReleaseManager', 'MP'];

// Зазор упаковки: впритык-интервалы (конец == начало) делят под-строку, а точки-вехи
// на одной дате — нет (строгое «<» ниже разводит совпадающие нулевой ширины по строкам).
const PACK_EPS = 0.01;

const minStr = (a: string, b: string) => (a < b ? a : b);
const maxStr = (a: string, b: string) => (a > b ? a : b);

export function buildGanttLayout(
  subTasks: SubTaskDto[],
  plannedStartDate: string | null,
  plannedEndDate: string | null,
  today: string,
): GanttLayout | null {
  const dated = subTasks.filter((s): s is SubTaskDto & { deadline: string } => !!s.deadline);
  if (dated.length === 0) return null;

  const dates = dated.flatMap((s) => (s.startDate ? [s.startDate, s.deadline] : [s.deadline]));
  const minDate = dates.reduce(minStr);
  const maxDate = dates.reduce(maxStr);

  // Окно задачи — основа оси; при его отсутствии берём границы из самих подзадач.
  // Даты вне окна не обрезаем, а расширяем ось — для приёмки правдивость дат важнее компактности.
  let axisStart = plannedStartDate ?? minDate;
  let axisEnd = plannedEndDate ?? maxDate;
  axisStart = minStr(axisStart, minDate);
  axisEnd = maxStr(axisEnd, maxDate);

  const start = dayjs(axisStart);
  const totalDays = dayjs(axisEnd).diff(start, 'day') + 1;
  const offset = (d: string) => dayjs(d).diff(start, 'day');
  const dayPct = (n: number) => (n / totalDays) * 100;

  const buildBar = (s: SubTaskDto & { deadline: string }): GanttBar => {
    const overdue = s.status === 'Pending' && s.deadline < today;
    const common = {
      id: s.id,
      subRow: 0,
      overdue,
      status: s.status,
      severity: s.severity,
      assigneeName: s.assigneeName,
      title: s.title,
      startDate: s.startDate,
      deadline: s.deadline,
    };
    if (s.startDate) {
      const days = Math.max(1, dayjs(s.deadline).diff(dayjs(s.startDate), 'day') + 1);
      return { ...common, kind: 'bar', leftPct: dayPct(offset(s.startDate)), widthPct: dayPct(days) };
    }
    // Веха в центре дня дедлайна: начало не выдумываем.
    return { ...common, kind: 'milestone', leftPct: dayPct(offset(s.deadline) + 0.5), widthPct: 0 };
  };

  const byRole = new Map<string, GanttBar[]>();
  for (const s of dated) {
    const bar = buildBar(s);
    const lane = byRole.get(s.role);
    if (lane) lane.push(bar);
    else byRole.set(s.role, [bar]);
  }

  const orderedRoles = [
    ...ROLE_ORDER.filter((r) => byRole.has(r)),
    ...[...byRole.keys()].filter((r) => !ROLE_ORDER.includes(r)),
  ];

  const lanes = orderedRoles.map<GanttLane>((role) => {
    const bars = byRole.get(role)!;
    const subRowCount = packLane(bars);
    return { role, bars, subRowCount };
  });

  // Центр сегодняшнего дня (как веха), чтобы линия не вставала на стык вчера/сегодня.
  const todayPct =
    today >= axisStart && today <= axisEnd ? dayPct(offset(today) + 0.5) : null;

  return { lanes, axisStart, axisEnd, totalDays, todayPct };
}

// Greedy first-fit: каждый бар — в первую под-строку, чья правая граница свободна.
function packLane(bars: GanttBar[]): number {
  const sorted = [...bars].sort((a, b) => a.leftPct - b.leftPct || a.widthPct - b.widthPct);
  const subRowEnds: number[] = [];
  for (const bar of sorted) {
    const packEnd = bar.leftPct + Math.max(bar.widthPct, PACK_EPS);
    let placed = false;
    for (let r = 0; r < subRowEnds.length; r += 1) {
      if (subRowEnds[r] < bar.leftPct + PACK_EPS) {
        bar.subRow = r;
        subRowEnds[r] = packEnd;
        placed = true;
        break;
      }
    }
    if (!placed) {
      bar.subRow = subRowEnds.length;
      subRowEnds.push(packEnd);
    }
  }
  return Math.max(1, subRowEnds.length);
}
