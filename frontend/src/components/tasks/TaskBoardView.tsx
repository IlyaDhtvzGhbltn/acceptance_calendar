import { useMemo, useState } from 'react';
import { Typography, Badge, Select, Checkbox, Button, Empty, Space } from 'antd';
import { useTasksBoard } from '../../hooks/useTasks';
import { useAuthStore } from '../../stores/authStore';
import { taskStatusColors, subTaskRoleLabels } from '../../constants/labels';
import { status, neutral } from '../../theme/tokens';
import { fullHeightScroll } from '../../constants/layout';
import AsyncBoundary from '../common/AsyncBoundary';
import TaskBoardCard from './TaskBoardCard';
import { filterBoardColumns, deriveBoardFilterOptions, type BoardFilters } from './filterTaskBoard';

const { Text } = Typography;

export default function TaskBoardView() {
  const { data, isLoading, isError, refetch } = useTasksBoard();
  const user = useAuthStore((s) => s.user);
  const [filters, setFilters] = useState<BoardFilters>({});

  const isExecutor =
    user?.role === 'SRE' || user?.role === 'Analyst' || user?.role === 'ReleaseManager';

  const allColumns = useMemo(() => data?.data ?? [], [data]);
  const options = useMemo(() => deriveBoardFilterOptions(allColumns), [allColumns]);
  const columns = useMemo(
    () => filterBoardColumns(allColumns, filters, user?.id),
    [allColumns, filters, user?.id],
  );

  const hasActiveFilters = Boolean(
    filters.contract || filters.role || filters.assigneeId || filters.onlyMine,
  );
  const canFilterMine = options.assignees.some((a) => a.id === user?.id);

  return (
    <div>
      {!isLoading && !isError && (
        <Space wrap style={{ marginBottom: 12 }}>
          {options.contracts.length > 1 && (
            <Select
              size="small"
              allowClear
              placeholder="Контракт"
              style={{ minWidth: 160 }}
              value={filters.contract || undefined}
              onChange={(contract) => setFilters((f) => ({ ...f, contract }))}
              options={options.contracts.map((c) => ({ value: c, label: c }))}
            />
          )}
          {options.roles.length > 0 && (
            <Select
              size="small"
              allowClear
              placeholder="Роль"
              style={{ minWidth: 180 }}
              value={filters.role || undefined}
              onChange={(role) => setFilters((f) => ({ ...f, role }))}
              options={options.roles
                .map((r) => ({ value: r, label: subTaskRoleLabels[r] ?? r }))
                .sort((a, b) => a.label.localeCompare(b.label))}
            />
          )}
          {options.assignees.length > 0 && (
            <Select
              size="small"
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Исполнитель"
              style={{ minWidth: 180 }}
              value={filters.assigneeId || undefined}
              onChange={(assigneeId) => setFilters((f) => ({ ...f, assigneeId }))}
              options={options.assignees.map((a) => ({ value: a.id, label: a.name }))}
            />
          )}
          {canFilterMine && (
            <Checkbox
              checked={Boolean(filters.onlyMine)}
              onChange={(e) => setFilters((f) => ({ ...f, onlyMine: e.target.checked }))}
            >
              Только мои
            </Checkbox>
          )}
          {hasActiveFilters && (
            <Button size="small" type="link" onClick={() => setFilters({})}>
              Сбросить
            </Button>
          )}
        </Space>
      )}

      <AsyncBoundary
        isLoading={isLoading}
        loadingRows={8}
        isError={isError}
        onRetry={refetch}
        errorTitle="Не удалось загрузить доску"
        isEmpty={columns.length === 0}
        empty={
          <Empty
            image={Empty.PRESENTED_IMAGE_SIMPLE}
            description={hasActiveFilters ? 'Нет задач по выбранным фильтрам' : 'Нет задач'}
          >
            {hasActiveFilters && <Button onClick={() => setFilters({})}>Сбросить фильтры</Button>}
          </Empty>
        }
      >
        <div style={{ display: 'flex', gap: 16, overflowX: 'auto', padding: '4px 0 16px' }}>
          {columns.map((col) => (
            <div
              key={col.status}
              style={{
                width: 280,
                minWidth: 280,
                background: neutral.bgLayout,
                borderRadius: 8,
                padding: 12,
                display: 'flex',
                flexDirection: 'column',
              }}
            >
              <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 12 }}>
                <Text strong>{col.statusLabel}</Text>
                <Badge
                  count={col.tasks.length}
                  style={{ backgroundColor: taskStatusColors[col.status] ?? status.neutral }}
                  showZero
                />
              </div>

              <div
                style={{
                  display: 'flex',
                  flexDirection: 'column',
                  gap: 8,
                  overflowY: 'auto',
                  // +56px ≈ высота панели фильтров над колонками (база — в fullHeightScroll).
                  maxHeight: fullHeightScroll(56),
                }}
              >
                {col.tasks.map((task) => (
                  <TaskBoardCard
                    key={task.id}
                    task={task}
                    currentUserId={user?.id}
                    isExecutor={isExecutor}
                  />
                ))}
              </div>
            </div>
          ))}
        </div>
      </AsyncBoundary>
    </div>
  );
}
