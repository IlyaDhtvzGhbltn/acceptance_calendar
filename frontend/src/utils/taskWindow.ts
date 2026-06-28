import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';

// День недоступен для периода подзадачи: нерабочий/прошлый (isDisabledDate) ИЛИ вне окна задачи
// [plannedStartDate, plannedEndDate]. Общий disabledDate для режима раздачи и ручного добора.
export function isOutsideTaskWindow(
  current: Dayjs,
  isDisabledDate: (d: Dayjs) => boolean,
  plannedStartDate?: string | null,
  plannedEndDate?: string | null,
): boolean {
  if (isDisabledDate(current)) return true;
  if (plannedStartDate && current.isBefore(dayjs(plannedStartDate), 'day')) return true;
  if (plannedEndDate && current.isAfter(dayjs(plannedEndDate), 'day')) return true;
  return false;
}
