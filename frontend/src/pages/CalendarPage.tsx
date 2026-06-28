import { useState, useEffect, type CSSProperties } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Button, theme } from 'antd';
import { PlusOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { taskStatusLabels, taskStatusTones } from '../constants/labels';
import { neutral, tone } from '../theme/tokens';
import CalendarView from '../components/calendar/CalendarView';
import CreateTaskModal from '../components/calendar/CreateTaskModal';
import { useNonWorkingDays } from '../hooks/useCalendar';
import { useAuthStore } from '../stores/authStore';
import PageHeader from '../components/common/PageHeader';

// Свёрнутая легенда — 5 обобщённых групп жизненного цикла; полный список статусов
// раскрывается по «Все статусы». Цвета — представители из палитры tone.*.
const summaryGroups: { label: string; color: string }[] = [
  { label: 'В работе', color: tone.green.dot },
  { label: 'На согласовании', color: tone.gold.dot },
  { label: 'ПСИ', color: tone.purple.dot },
  { label: 'Завершено', color: tone.grey.dot },
  { label: 'Проблемы', color: tone.red.dot },
];

// Полный список для раскрытия — все статусы в порядке их объявления в карте меток.
const allStatusKeys = Object.keys(taskStatusLabels);

// Пункт легенды — обведённая пилюля (как в макете «новый вид»): белый фон, мягкая рамка,
// внутри маркер + подпись. Стиль общий для статусов и блока «Особое».
const legendChipStyle: CSSProperties = {
  display: 'inline-flex',
  alignItems: 'center',
  gap: 7,
  fontSize: 13,
  background: neutral.bgContainer,
  border: `1px solid ${neutral.border}`,
  borderRadius: 20,
  padding: '4px 12px',
};

function LegendItem({ color, label }: { color: string; label: string }) {
  return (
    <span style={legendChipStyle}>
      <span
        style={{ display: 'inline-block', width: 9, height: 9, borderRadius: '50%', backgroundColor: color }}
      />
      {label}
    </span>
  );
}

type ReworkParams = { parentTaskId: string; stageId: string; contractNumber?: string };

// Доработка: переход из карточки приносит параметры в URL. Читаем синхронно через lazy useState,
// а не setState в эффекте — иначе каскадный ререндер на маунте.
function readReworkFromUrl(): ReworkParams | null {
  const params = new URLSearchParams(window.location.search);
  const parentTaskId = params.get('parentTaskId');
  const stageId = params.get('stageId');
  if (!parentTaskId || !stageId) return null;
  return { parentTaskId, stageId, contractNumber: params.get('contractNumber') ?? undefined };
}

export default function CalendarPage() {
  const user = useAuthStore((s) => s.user);
  const { token } = theme.useToken();
  const [, setSearchParams] = useSearchParams();
  const { isDisabledDate, isLoading: slotsLoading } = useNonWorkingDays();

  // Единственный CreateTaskModal на странице. Три триггера: кнопка (без предзаполнения),
  // клик по дню (initialStartDate), доработка (rework — из URL query-params).
  const [rework, setRework] = useState<ReworkParams | null>(readReworkFromUrl);
  const [createOpen, setCreateOpen] = useState<boolean>(rework !== null);
  const [initialStartDate, setInitialStartDate] = useState<string | undefined>();
  const [showAllStatuses, setShowAllStatuses] = useState(false);

  const canCreate = user?.role === 'RP' || user?.role === 'MP' || user?.role === 'Admin';

  // Чистим query-params после захвата, чтобы перезагрузка/ремаунт не открыли модал доработки снова.
  useEffect(() => {
    if (rework) setSearchParams({}, { replace: true });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Клик по дню: нерабочие/прошлые дни не открывают модал (та же семантика, что у RangePicker).
  // Пока слоты грузятся, nonWorkingDays пуст — гард недостоверен, поэтому клик игнорируем.
  const handleDayClick = (dateStr: string) => {
    if (slotsLoading || isDisabledDate(dayjs(dateStr))) return;
    setInitialStartDate(dateStr);
    setCreateOpen(true);
  };

  const handleCreateClose = () => {
    setCreateOpen(false);
    setInitialStartDate(undefined);
    setRework(null);
  };

  // Кнопка всегда открывает чистую форму — без подставленной даты от предыдущего клика.
  const handleCreateClick = () => {
    setInitialStartDate(undefined);
    setCreateOpen(true);
  };

  return (
    <div>
      <PageHeader
        title="Календарь"
        breadcrumb={[{ title: 'Календарь' }]}
        actions={
          canCreate && (
            <Button type="primary" icon={<PlusOutlined />} onClick={handleCreateClick}>
              Создать задачу
            </Button>
          )
        }
      />
      <div style={{ marginBottom: 16 }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 10 }}>
          {summaryGroups.map((g) => (
            <LegendItem key={g.label} color={g.color} label={g.label} />
          ))}
          {/* Пожелание РП — особый код календаря (пунктирный teal-бар), в макете его нет → 6-я пилюля. */}
          <span style={legendChipStyle}>
            <span
              style={{
                display: 'inline-block',
                width: 9,
                height: 9,
                borderRadius: '50%',
                backgroundColor: tone.cyan.bg,
                border: `1px dashed ${tone.cyan.dot}`,
              }}
            />
            Пожелание РП
          </span>
          <Button
            type="link"
            size="small"
            style={{ paddingInline: 0, fontSize: 13 }}
            onClick={() => setShowAllStatuses((v) => !v)}
          >
            {showAllStatuses ? 'Свернуть' : `Все статусы (${allStatusKeys.length})`}
          </Button>
        </div>

        {showAllStatuses && (
          <div
            style={{
              display: 'flex',
              flexWrap: 'wrap',
              gap: '8px 18px',
              background: neutral.tableHeader,
              border: `1px solid ${neutral.border}`,
              borderRadius: 10,
              padding: '12px 14px',
              marginTop: 12,
            }}
          >
            {allStatusKeys.map((key) => (
              <span
                key={key}
                style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: 12, color: token.colorTextSecondary }}
              >
                <span
                  style={{ display: 'inline-block', width: 8, height: 8, borderRadius: '50%', backgroundColor: (taskStatusTones[key] ?? tone.neutral).dot }}
                />
                {taskStatusLabels[key]}
              </span>
            ))}
          </div>
        )}
      </div>
      <CalendarView onDateClick={canCreate ? handleDayClick : undefined} />
      <CreateTaskModal
        open={createOpen}
        initialStartDate={initialStartDate}
        parentTaskId={rework?.parentTaskId}
        stageId={rework?.stageId}
        contractNumber={rework?.contractNumber}
        onClose={handleCreateClose}
      />
    </div>
  );
}
