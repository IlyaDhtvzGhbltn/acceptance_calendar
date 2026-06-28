import type { EventInput } from '@fullcalendar/core';
import type { CalendarTaskDto, DateSlotDto, DesiredWindowDto, PsiWindowDto } from '../../api/types';
import { taskStatusTones } from '../../constants/labels';
import { tone, calendar } from '../../theme/tokens';

// Локальная дата YYYY-MM-DD без сдвига часового пояса.
export function toLocalDateStr(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

// FullCalendar трактует end как эксклюзивный — прибавляем день, чтобы интервал включал последнюю дату.
export function addOneDay(dateStr: string): string {
  const [y, m, d] = dateStr.split('-').map(Number);
  const date = new Date(y, m - 1, d + 1);
  return toLocalDateStr(date);
}

export const slotColors: Record<string, string> = {
  Blocked: calendar.slotBlocked,
  Booked: calendar.slotBooked,
  Weekend: calendar.slotWeekend,
  Holiday: calendar.slotHoliday,
};

// Контекст согласования: задачи того же ГК, выбранный диапазон МП, окно-пожелание текущей задачи.
export const SAME_CONTRACT_COLOR = calendar.sameContract;
export const SELECTED_RANGE_COLOR = calendar.selectedRange;
export const THIS_WISH_COLOR = tone.blue.dot;

// Задачи с назначенными датами. highlightContractNumber подсвечивает задачи того же ГК
// (contractId в DTO нет — сравниваем по номеру контракта).
export function buildTaskEvents(
  tasks: CalendarTaskDto[] | null | undefined,
  highlightContractNumber?: string,
): EventInput[] {
  if (!tasks) return [];
  return tasks.map((task) => {
    const sameContract = !!highlightContractNumber && task.contractNumber === highlightContractNumber;
    // Светлая плашка из палитры статус-чипов (tone): фон + текст; левый бар цвета статуса
    // навешивает eventDidMount (FC рисует рамку по периметру — гасим её прозрачным borderColor).
    const t = taskStatusTones[task.status] ?? tone.neutral;
    return {
      id: task.id,
      title: `${task.contractNumber} — ${task.stageName}`,
      start: task.plannedStartDate,
      end: addOneDay(task.plannedEndDate),
      backgroundColor: t.bg,
      borderColor: 'transparent',
      textColor: t.fg,
      extendedProps: { ...task, sameContract, barColor: t.dot },
    };
  });
}

// Фоновые слоты: блокировка ±3, занятость, выходные/праздники. slotStatus нужен для детекции пересечений.
export function buildSlotEvents(slots: DateSlotDto[] | null | undefined): EventInput[] {
  if (!slots) return [];
  return slots
    .filter((slot) => slot.status in slotColors)
    .map((slot) => ({
      start: slot.date,
      end: addOneDay(slot.date),
      display: 'background' as const,
      backgroundColor: slotColors[slot.status],
      extendedProps: { slotStatus: slot.status },
    }));
}

// Окна-пожелания РП: задачи ещё без дат. Пунктирный teal левый бар (см. eventDidMount).
// excludeId исключает текущую задачу (её пожелание показывается выделенным слоем thisTaskWish).
export function buildWishEvents(
  wishes: DesiredWindowDto[] | null | undefined,
  excludeId?: string,
): EventInput[] {
  if (!wishes) return [];
  return wishes
    .filter((wish) => wish.id !== excludeId)
    .map((wish) => ({
    id: wish.id,
    title: `${wish.contractNumber} — ${wish.stageName} (пожелание)`,
    start: wish.desiredStartDate,
    end: addOneDay(wish.desiredEndDate),
    backgroundColor: tone.cyan.bg,
    borderColor: 'transparent',
    textColor: tone.cyan.fg,
    extendedProps: { ...wish, isWish: true, barColor: tone.cyan.dot, barDashed: true },
  }));
}

// Окна ПСИ: даты-пожелание стадии ПСИ. Пунктирный фиолетовый левый бар.
export function buildPsiWindowEvents(windows: PsiWindowDto[] | null | undefined): EventInput[] {
  if (!windows) return [];
  return windows.map((w) => ({
    id: w.id,
    title: `${w.contractNumber} — ${w.stageName} (ПСИ)`,
    start: w.psiStartDate,
    end: addOneDay(w.psiEndDate),
    backgroundColor: tone.purple.bg,
    borderColor: 'transparent',
    textColor: tone.purple.fg,
    extendedProps: { ...w, isPsiWindow: true, barColor: tone.purple.dot, barDashed: true },
  }));
}
