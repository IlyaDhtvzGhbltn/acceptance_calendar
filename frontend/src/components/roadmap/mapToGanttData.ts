import { taskStatusColors, taskStatusLabels } from '../../constants/labels';
import { status } from '../../theme/tokens';
import { formatDate } from '../../utils/dateUtils';
import type { RoadmapContractDto } from '../../api/types';

// Формат данных DHTMLX Gantt (gantt.parse). Держим узким — только используемые поля.
export interface GanttTask {
  id: string;
  text: string;
  tooltip: string;
  start_date: Date;
  duration: number;
  parent?: string;
  type?: string;
  open?: boolean;
  color?: string;
  textColor?: string;
}

export interface GanttData {
  data: GanttTask[];
  links: never[];
}

export interface RoadmapLegendItem {
  value: string;
  label: string;
  color: string;
}

// Статус на барах кодируется только цветом → легенда обязательна. Показываем
// лишь статусы, реально присутствующие в данных, в каноническом порядке.
const STATUS_ORDER = Object.keys(taskStatusLabels);

export function buildRoadmapLegend(contracts: RoadmapContractDto[]): RoadmapLegendItem[] {
  const present = new Set<string>();
  for (const contract of contracts) {
    for (const task of contract.tasks) present.add(task.status);
  }
  return [...present]
    .sort((a, b) => STATUS_ORDER.indexOf(a) - STATUS_ORDER.indexOf(b))
    .map((s) => ({
      value: s,
      label: taskStatusLabels[s] ?? s,
      color: taskStatusColors[s] ?? status.neutral,
    }));
}

const MS_PER_DAY = 86_400_000;

// Альфа «примерных» (не финальных) дат: полупрозрачный бар (≈60%). Единый источник
// для маппера баров и образца в легенде — иначе прозрачность разъедется.
export const DIMMED_ALPHA = '99';

function toGanttDate(dateStr: string): Date {
  return new Date(dateStr + 'T00:00:00');
}

// Длительность включительно: старт == конец → 1 день.
export function inclusiveDays(start: string, end: string): number {
  const diff = Math.round((toGanttDate(end).getTime() - toGanttDate(start).getTime()) / MS_PER_DAY);
  return Math.max(1, diff + 1);
}

// ПСИ-допоказ и круг доработки помечаем явно — иначе на таймлайне их не отличить от обычной приёмки.
function barPrefix(isPsiRound: boolean, isRework: boolean): string {
  if (isPsiRound) return 'ПСИ ';
  if (isRework) return '↻ ';
  return '';
}

function roundNote(isPsiRound: boolean, isRework: boolean): string {
  if (isPsiRound) return ' · ПСИ-допоказ';
  if (isRework) return ' · круг доработки';
  return '';
}

// Одна разворачиваемая полоса (project) на ГК, под ней бары приёмок.
export function mapToGanttData(contracts: RoadmapContractDto[]): GanttData {
  const tasks: GanttTask[] = [];

  for (const contract of contracts) {
    if (!contract.earliestDate || !contract.latestDate) continue;

    const contractLabel = `${contract.contractNumber} — ${contract.systemName}`;
    tasks.push({
      id: `c_${contract.id}`,
      text: contractLabel,
      tooltip: contractLabel,
      start_date: toGanttDate(contract.earliestDate),
      duration: inclusiveDays(contract.earliestDate, contract.latestDate),
      type: 'project',
      open: true,
    });

    for (const task of contract.tasks) {
      const base = taskStatusColors[task.status] ?? status.neutral;
      // Примерные (не финальные) даты — полупрозрачным баром, как сатурация в календаре.
      const color = task.isFinalDate ? base : base + DIMMED_ALPHA;
      const statusLabel = taskStatusLabels[task.status] ?? task.status;

      tasks.push({
        id: `t_${task.id}`,
        text: `${barPrefix(task.isPsiRound, task.isRework)}Э${task.stageNumber}`,
        // Подсказка несёт то, чего нет на узком баре: этап, статус, тип круга, период.
        tooltip:
          `Этап ${task.stageNumber} · ${statusLabel}${roundNote(task.isPsiRound, task.isRework)}` +
          ` · ${formatDate(task.startDate)} – ${formatDate(task.endDate)}`,
        start_date: toGanttDate(task.startDate),
        duration: inclusiveDays(task.startDate, task.endDate),
        parent: `c_${contract.id}`,
        color,
        textColor: '#fff',
      });
    }
  }

  return { data: tasks, links: [] };
}
