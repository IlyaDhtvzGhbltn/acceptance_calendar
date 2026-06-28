import { useEffect, useMemo, useRef, useState } from 'react';
import { Card, Empty, Radio, Spin, Result, Button, Typography, Space } from 'antd';
import { ReloadOutlined } from '@ant-design/icons';
import { gantt } from 'dhtmlx-gantt';
import 'dhtmlx-gantt/codebase/dhtmlxgantt.css';
import { useRoadmap } from '../hooks/useRoadmap';
import { mapToGanttData, buildRoadmapLegend, DIMMED_ALPHA, type GanttTask } from '../components/roadmap/mapToGanttData';
import PageHeader from '../components/common/PageHeader';
import { fullHeightScroll } from '../constants/layout';
import { status, neutral } from '../theme/tokens';

const { Text } = Typography;

type ZoomLevel = 'year' | 'quarter' | 'month';

// Элемент легенды: цветной образец (статус / «примерные даты») либо текстовый
// значок (↻, ПСИ) — статус на барах кодируется только цветом, без ключа не читается.
function LegendChip({ color, symbol, label }: { color?: string; symbol?: string; label: string }) {
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
      {symbol ? (
        <Text strong style={{ fontSize: 12, lineHeight: 1 }}>
          {symbol}
        </Text>
      ) : (
        <span
          style={{ width: 12, height: 12, borderRadius: 3, backgroundColor: color, display: 'inline-block' }}
        />
      )}
      <Text type="secondary" style={{ fontSize: 12 }}>
        {label}
      </Text>
    </span>
  );
}

const zoomOptions = [
  { label: 'Год', value: 'year' as ZoomLevel },
  { label: 'Квартал', value: 'quarter' as ZoomLevel },
  { label: 'Месяц', value: 'month' as ZoomLevel },
];

// Форматтер даты грид-колонки: токены только числовые → локалезависимости нет, создаём один раз.
const formatGanttDate = gantt.date.date_to_str('%d.%m.%Y');

function configureScales(level: ZoomLevel) {
  switch (level) {
    case 'year':
      gantt.config.scales = [
        { unit: 'year', step: 1, format: '%Y' },
        {
          unit: 'month',
          step: 3,
          format: (date: Date) => `Q${Math.ceil((date.getMonth() + 1) / 3)}`,
        },
      ];
      gantt.config.min_column_width = 80;
      break;
    case 'quarter':
      gantt.config.scales = [
        { unit: 'year', step: 1, format: '%Y' },
        { unit: 'month', step: 1, format: '%M' },
      ];
      gantt.config.min_column_width = 40;
      break;
    case 'month':
      gantt.config.scales = [
        { unit: 'month', step: 1, format: '%F %Y' },
        { unit: 'day', step: 1, format: '%d' },
      ];
      gantt.config.min_column_width = 25;
      break;
  }
}

export default function RoadmapPage() {
  const ganttContainerRef = useRef<HTMLDivElement>(null);
  const [zoomLevel, setZoomLevel] = useState<ZoomLevel>('year');
  const ganttInitialized = useRef(false);

  const { data, isLoading, error, refetch } = useRoadmap();

  const ganttData = useMemo(() => {
    const contracts = data?.data?.contracts;
    if (!contracts) return null;
    return mapToGanttData(contracts);
  }, [data]);

  const legend = useMemo(() => {
    const contracts = data?.data?.contracts;
    return contracts ? buildRoadmapLegend(contracts) : [];
  }, [data]);

  useEffect(() => {
    if (!ganttContainerRef.current) return;

    gantt.locale.date = {
      month_full: ['Январь', 'Февраль', 'Март', 'Апрель', 'Май', 'Июнь',
        'Июль', 'Август', 'Сентябрь', 'Октябрь', 'Ноябрь', 'Декабрь'],
      month_short: ['Янв', 'Фев', 'Мар', 'Апр', 'Май', 'Июн',
        'Июл', 'Авг', 'Сен', 'Окт', 'Ноя', 'Дек'],
      day_full: ['Воскресенье', 'Понедельник', 'Вторник', 'Среда', 'Четверг', 'Пятница', 'Суббота'],
      day_short: ['Вс', 'Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб'],
    };

    gantt.config.readonly = true;
    gantt.config.date_format = '%Y-%m-%d %H:%i';
    gantt.config.open_tree_initially = true;
    gantt.config.show_links = false;
    gantt.config.drag_move = false;
    gantt.config.drag_resize = false;
    gantt.config.drag_progress = false;
    gantt.config.details_on_create = false;
    gantt.config.details_on_dblclick = false;
    gantt.config.show_quick_info = false;
    gantt.config.autofit = false;
    gantt.config.row_height = 32;

    gantt.config.columns = [
      { name: 'text', label: 'Название', tree: true, width: 280, resize: true },
      {
        name: 'start_date',
        label: 'Начало',
        align: 'center',
        width: 90,
        // Единый формат DD.MM.YYYY; date_format оставлен для парсинга входных дат.
        template: (task) => formatGanttDate(task.start_date),
      },
      { name: 'duration', label: 'Дней', align: 'center', width: 50 },
    ];

    gantt.templates.task_class = (_start, _end, task) =>
      (task as unknown as GanttTask).type === 'project' ? 'gantt_project_task' : '';

    gantt.templates.tooltip_text = (_start, _end, task) =>
      (task as unknown as GanttTask).tooltip;

    // Метка этапа — справа от бара, чтобы не обрезалась на узких барах (зум «Год»);
    // внутри бара текст не рисуем. Имя ГК оставляем внутри project-полосы.
    gantt.templates.task_text = (_start, _end, task) => {
      const t = task as unknown as GanttTask;
      return t.type === 'project' ? t.text : '';
    };
    gantt.templates.rightside_text = (_start, _end, task) => {
      const t = task as unknown as GanttTask;
      return t.type === 'project' ? '' : t.text;
    };

    configureScales(zoomLevel);
    gantt.init(ganttContainerRef.current);
    ganttInitialized.current = true;

    return () => {
      ganttInitialized.current = false;
      gantt.clearAll();
    };
    // Инициализация Ганта — разовая; смена зума и данных обрабатывается отдельными эффектами.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (!ganttInitialized.current) return;
    configureScales(zoomLevel);
    gantt.render();
  }, [zoomLevel]);

  useEffect(() => {
    if (!ganttInitialized.current || !ganttData) return;
    gantt.clearAll();
    gantt.parse(ganttData);
  }, [ganttData]);

  const isEmpty = !isLoading && !error && ganttData !== null && ganttData.data.length === 0;
  const showGantt = !isLoading && !error && !isEmpty;

  return (
    <div>
      <PageHeader title="Дорожная карта" breadcrumb={[{ title: 'Дорожная карта' }]} />
      <Card style={{ marginBottom: 16 }}>
        <Space direction="vertical" size="middle" style={{ width: '100%' }}>
          <Radio.Group
            optionType="button"
            buttonStyle="solid"
            value={zoomLevel}
            onChange={(e) => setZoomLevel(e.target.value)}
            options={zoomOptions}
          />
          {showGantt && legend.length > 0 && (
            <Space size={[16, 8]} wrap>
              {legend.map((item) => (
                <LegendChip key={item.value} color={item.color} label={item.label} />
              ))}
              <LegendChip symbol="↻" label="круг доработки" />
              <LegendChip symbol="ПСИ" label="ПСИ-допоказ" />
              {/* Нейтральный приглушённый образец: полупрозрачность = «примерные», независимо от статуса. */}
              <LegendChip color={status.neutral + DIMMED_ALPHA} label="примерные даты" />
            </Space>
          )}
        </Space>
      </Card>
      <Card styles={{ body: { padding: 0, overflow: 'hidden' } }}>
        {isLoading && (
          <div style={{ display: 'flex', justifyContent: 'center', padding: 64 }}>
            <Spin size="large" />
          </div>
        )}
        {error && (
          <Result
            status="error"
            title="Не удалось загрузить дорожную карту"
            subTitle="Проверьте соединение и повторите попытку."
            extra={
              <Button icon={<ReloadOutlined />} onClick={() => refetch()}>
                Повторить
              </Button>
            }
          />
        )}
        {isEmpty && (
          <div style={{ display: 'flex', justifyContent: 'center', padding: 64 }}>
            <Empty description="Нет данных для отображения" />
          </div>
        )}
        <div
          ref={ganttContainerRef}
          style={{
            width: '100%',
            height: fullHeightScroll(),
            display: showGantt ? 'block' : 'none',
          }}
        />
      </Card>
      <style>{`
        .gantt_project_task .gantt_task_line {
          background-color: ${neutral.tableHeader};
          border: 1px solid ${neutral.border};
        }
        .gantt_project_task .gantt_task_line .gantt_task_progress {
          display: none;
        }
      `}</style>
    </div>
  );
}
