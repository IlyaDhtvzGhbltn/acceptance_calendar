import { differenceInCalendarDays, format, parseISO } from 'date-fns';
import { toZonedTime } from 'date-fns-tz';

const MOSCOW_TZ = 'Europe/Moscow';

export function toMoscowTime(utcDateString: string): Date {
  return toZonedTime(parseISO(utcDateString), MOSCOW_TZ);
}

export function formatMoscowDateTime(
  utcDateString: string,
  fmt: string = 'dd.MM.yyyy HH:mm',
): string {
  const moscowDate = toMoscowTime(utcDateString);
  return format(moscowDate, fmt);
}

export function formatDate(date: string | null): string {
  if (!date) return '—';
  const [y, m, d] = date.split('-');
  return `${d}.${m}.${y}`;
}

// Сегодня в часовом поясе бизнеса (Москва), формат YYYY-MM-DD — для сравнения с дедлайнами.
export function getMoscowToday(): string {
  return format(toZonedTime(new Date(), MOSCOW_TZ), 'yyyy-MM-dd');
}

// Срок просрочен, если плановое окончание раньше сегодняшнего дня бизнеса.
// Лексикографическое сравнение YYYY-MM-DD = хронологическое (та же идиома, что в карточке задачи/Ганте).
export function isOverdue(plannedEndDate: string | null, today: string = getMoscowToday()): boolean {
  return plannedEndDate != null && plannedEndDate < today;
}

export type SlaTone = 'overdue' | 'today' | 'soon';
export interface SlaInfo {
  text: string;
  tone: SlaTone;
}

// SLA-подпись срока относительно сегодня: просрочка / сегодня / остаток дней.
// null — если даты нет или она невалидна (невычислимый срок не показываем, а не рисуем «NaN»).
export function formatSla(plannedEndDate: string | null, today: string = getMoscowToday()): SlaInfo | null {
  if (!plannedEndDate) return null;
  const diff = differenceInCalendarDays(parseISO(plannedEndDate), parseISO(today));
  if (Number.isNaN(diff)) return null;
  if (diff < 0) return { text: `просрочено ${-diff} дн.`, tone: 'overdue' };
  if (diff === 0) return { text: 'сегодня', tone: 'today' };
  return { text: `через ${diff} дн.`, tone: 'soon' };
}

// Число рабочих дней в диапазоне [start, end] включительно: все дни минус нерабочие из множества.
export function countWorkingDays(start: string, end: string, nonWorkingDays: Set<string>): number {
  if (!start || !end) return 0;
  const [sy, sm, sd] = start.split('-').map(Number);
  const [ey, em, ed] = end.split('-').map(Number);
  const cur = new Date(sy, sm - 1, sd);
  const last = new Date(ey, em - 1, ed);
  if (cur > last) return 0;
  let count = 0;
  while (cur <= last) {
    const key = `${cur.getFullYear()}-${String(cur.getMonth() + 1).padStart(2, '0')}-${String(cur.getDate()).padStart(2, '0')}`;
    if (!nonWorkingDays.has(key)) count++;
    cur.setDate(cur.getDate() + 1);
  }
  return count;
}
