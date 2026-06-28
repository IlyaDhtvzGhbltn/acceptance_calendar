import { useState, useMemo, useRef, useEffect } from 'react';
import FullCalendar from '@fullcalendar/react';
import dayGridPlugin from '@fullcalendar/daygrid';
import multiMonthPlugin from '@fullcalendar/multimonth';
import interactionPlugin from '@fullcalendar/interaction';
import type { DateClickArg } from '@fullcalendar/interaction';
import ruLocale from '@fullcalendar/core/locales/ru';
import type { DatesSetArg, EventClickArg, EventMountArg, DateSelectArg, EventInput } from '@fullcalendar/core';
import { useCalendarView, useCalendarSlots, useCalendarWishes, useCalendarPsiWindows } from '../../hooks/useCalendar';
import {
  toLocalDateStr,
  addOneDay,
  buildTaskEvents,
  buildSlotEvents,
  buildWishEvents,
  buildPsiWindowEvents,
  SAME_CONTRACT_COLOR,
  SELECTED_RANGE_COLOR,
  THIS_WISH_COLOR,
} from './calendarEvents';
import { tone } from '../../theme/tokens';

interface DateRange {
  start: string;
  end: string;
}

interface AvailabilityCalendarProps {
  // Интерактив: выделение диапазона мышью (select). По умолчанию — только просмотр.
  interactive?: boolean;
  onSelectRange?: (start: string, end: string) => void;
  // Подсветить выбранный диапазон (start/end включительно).
  selectedRange?: DateRange | null;
  // Запрет выделения: получает границы span (end эксклюзивный), возвращает можно ли.
  selectAllow?: (startStr: string, endExclusiveStr: string) => boolean;
  // Задачи этого ГК — особым бордером (contractId в DTO нет, сравнение по номеру).
  highlightContractNumber?: string;
  // Окно-пожелание именно текущей задачи — поверх остального.
  thisTaskWish?: DateRange | null;
  // Id задачи, чьё пожелание показано выделенным — исключаем из общего слоя, чтобы не дублировать.
  excludeWishId?: string;
  // Месяц первичного позиционирования (YYYY-MM-DD); по умолчанию — текущий.
  initialMonthOf?: string;
  onDatesSet?: (from: string, to: string) => void;
  // Клик по событию: если не задан — события некликабельны (режим контекста).
  onEventClick?: (taskId: string, arg: EventClickArg) => void;
  // Клик по пустой ячейке дня: подключает interactionPlugin, передаёт дату YYYY-MM-DD.
  onDateClick?: (dateStr: string) => void;
  height?: number | 'auto';
}

export default function AvailabilityCalendar({
  interactive = false,
  onSelectRange,
  selectedRange,
  selectAllow,
  highlightContractNumber,
  thisTaskWish,
  excludeWishId,
  initialMonthOf,
  onDatesSet,
  onEventClick,
  onDateClick,
  height = 'auto',
}: AvailabilityCalendarProps) {
  const calRef = useRef<FullCalendar>(null);
  const containerRef = useRef<HTMLDivElement>(null);

  // Диапазон задаёт сам FullCalendar через datesSet (синхронно при маунте) — не грузим
  // по календарному месяцу до того, как известна реальная видимая сетка (6 недель).
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');

  // В модалке/Drawer FullCalendar считает ширину по сжатому (ещё анимируемому) контейнеру —
  // следим за его реальным размером и пересчитываем (throttle через rAF).
  useEffect(() => {
    const el = containerRef.current;
    if (!el || typeof ResizeObserver === 'undefined') return;
    let raf = 0;
    const ro = new ResizeObserver(() => {
      cancelAnimationFrame(raf);
      raf = requestAnimationFrame(() => calRef.current?.getApi().updateSize());
    });
    ro.observe(el);
    return () => {
      cancelAnimationFrame(raf);
      ro.disconnect();
    };
  }, []);

  const { data: tasksResponse } = useCalendarView({ from, to });
  const { data: slotsResponse } = useCalendarSlots({ from, to });
  const { data: wishesResponse } = useCalendarWishes({ from, to });
  const { data: psiResponse } = useCalendarPsiWindows({ from, to });

  const events = useMemo<EventInput[]>(() => {
    const list: EventInput[] = [
      ...buildTaskEvents(tasksResponse?.data, highlightContractNumber),
      ...buildWishEvents(wishesResponse?.data, excludeWishId),
      ...buildPsiWindowEvents(psiResponse?.data),
      ...buildSlotEvents(slotsResponse?.data),
    ];
    if (thisTaskWish) {
      list.push({
        start: thisTaskWish.start,
        end: addOneDay(thisTaskWish.end),
        backgroundColor: tone.blue.bg,
        borderColor: 'transparent',
        textColor: tone.blue.fg,
        title: 'Окно-пожелание РП',
        extendedProps: { isThisWish: true, barColor: THIS_WISH_COLOR, barDashed: true },
      });
    }
    // Выбранный диапазон — последним, поверх фоновых слотов.
    if (selectedRange) {
      list.push({
        start: selectedRange.start,
        end: addOneDay(selectedRange.end),
        display: 'background',
        backgroundColor: SELECTED_RANGE_COLOR,
        extendedProps: { isSelection: true },
      });
    }
    return list;
  }, [tasksResponse, wishesResponse, psiResponse, slotsResponse, highlightContractNumber, thisTaskWish, excludeWishId, selectedRange]);

  const handleDatesSet = (arg: DatesSetArg) => {
    const f = toLocalDateStr(arg.start);
    const t = toLocalDateStr(arg.end);
    setFrom(f);
    setTo(t);
    onDatesSet?.(f, t);
  };

  // Вид события — светлая плашка с левым акцентным баром (FC рисует рамку по периметру —
  // гасим прозрачным borderColor в EventInput). Фоновые слоты и выделение диапазона не трогаем.
  const handleEventDidMount = (arg: EventMountArg) => {
    const ep = arg.event.extendedProps;
    if (arg.event.display === 'background' || ep.slotStatus || ep.isSelection) return;
    const barColor = ep.sameContract ? SAME_CONTRACT_COLOR : ep.barColor;
    if (!barColor) return;
    // Контур (Solid статуса, ~3:1 к белой ячейке) — событие читается и при светлой заливке;
    // левый бар толще: 4px для «того же ГК», dashed для пожеланий/ПСИ.
    arg.el.style.border = `1px solid ${barColor}`;
    arg.el.style.borderLeft = `${ep.sameContract ? '4px' : '3px'} ${ep.barDashed ? 'dashed' : 'solid'} ${barColor}`;
    arg.el.style.borderRadius = '4px';
  };

  const handleEventClick = (arg: EventClickArg) => {
    const taskId = arg.event.id;
    if (taskId) onEventClick?.(taskId, arg);
  };

  const handleSelect = (arg: DateSelectArg) => {
    const startStr = toLocalDateStr(arg.start);
    // FC end эксклюзивный → последний выбранный день = end − 1.
    const endStr = toLocalDateStr(new Date(arg.end.getTime() - 86400000));
    onSelectRange?.(startStr, endStr);
  };

  const handleDateClick = (arg: DateClickArg) => {
    onDateClick?.(toLocalDateStr(arg.date));
  };

  // interactionPlugin нужен и для выделения диапазона (select), и для клика по дню (dateClick).
  const interactionEnabled = interactive || !!onDateClick;
  const plugins = interactionEnabled
    ? [dayGridPlugin, multiMonthPlugin, interactionPlugin]
    : [dayGridPlugin, multiMonthPlugin];

  return (
    <div ref={containerRef}>
      <FullCalendar
        ref={calRef}
        plugins={plugins}
        initialView="dayGridMonth"
        initialDate={initialMonthOf || undefined}
        locales={[ruLocale]}
        locale="ru"
        events={events}
        datesSet={handleDatesSet}
        eventClick={onEventClick ? handleEventClick : undefined}
        dateClick={onDateClick ? handleDateClick : undefined}
        eventDidMount={handleEventDidMount}
        selectable={interactive}
        selectMirror={interactive}
        unselectAuto={false}
        selectAllow={
          interactive && selectAllow
            ? (span) => selectAllow(toLocalDateStr(span.start), toLocalDateStr(span.end))
            : undefined
        }
        select={interactive ? handleSelect : undefined}
        height={height}
        headerToolbar={{
          left: 'prev,next today',
          center: 'title',
          right: 'dayGridMonth,multiMonthYear',
        }}
        buttonText={{ today: 'Сегодня', month: 'Месяц', year: 'Год' }}
      />
    </div>
  );
}
