import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Table, Select, Space, Button, Tooltip, Empty } from 'antd';
import { EditOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import { useMySubTasks } from '../hooks/useSubTasks';
import { useAuthStore } from '../stores/authStore';
import { subTaskStatusLabels } from '../constants/labels';
import { formatMoscowDateTime } from '../utils/dateUtils';
import ReassignSubTaskModal, { type ReassignTarget } from '../components/tasks/ReassignSubTaskModal';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';
import SubTaskStatusTag from '../components/tasks/SubTaskStatusTag';
import type { MySubTaskDto } from '../api/types';

const statusOptions = Object.entries(subTaskStatusLabels).map(([value, label]) => ({
  value,
  label,
}));

export default function MySubTasksPage() {
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);
  const [selectedStatus, setSelectedStatus] = useState<string | undefined>();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [reassignTarget, setReassignTarget] = useState<ReassignTarget | null>(null);

  const { data, isLoading, isError, refetch } = useMySubTasks({ status: selectedStatus, page, pageSize });
  const pagedList = data?.data;

  const isLead = !!user?.isLead;

  const columns: ColumnsType<MySubTaskDto> = [
    {
      title: 'ГК номер',
      dataIndex: 'contractNumber',
      key: 'contractNumber',
    },
    {
      title: 'Система',
      dataIndex: 'systemName',
      key: 'systemName',
    },
    {
      title: 'Этап',
      dataIndex: 'stageName',
      key: 'stageName',
    },
    {
      title: 'Задание',
      dataIndex: 'title',
      key: 'title',
    },
    {
      title: 'Статус',
      dataIndex: 'status',
      key: 'status',
      render: (status: string) => <SubTaskStatusTag status={status} />,
    },
    {
      title: 'Дата создания',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (createdAt: string) => formatMoscowDateTime(createdAt),
    },
    // Лид раздаёт работу своей роли — может сменить исполнителя нерешённой подзадачи.
    ...(isLead
      ? [
          {
            title: 'Действия',
            key: 'actions',
            width: 120,
            render: (_: unknown, record: MySubTaskDto) =>
              record.status === 'Pending' && record.role === user?.role ? (
                <Tooltip title="Сменить исполнителя">
                  <Button
                    type="text"
                    size="small"
                    icon={<EditOutlined />}
                    onClick={(e) => {
                      e.stopPropagation();
                      setReassignTarget({
                        id: record.id,
                        role: record.role,
                        assigneeName: user?.fullName,
                      });
                    }}
                  />
                </Tooltip>
              ) : null,
          },
        ]
      : []),
  ];

  return (
    <div>
      <PageHeader title="Мои подзадачи" breadcrumb={[{ title: 'Мои подзадачи' }]} />

      <Space style={{ marginBottom: 16 }}>
        <Select
          placeholder="Фильтр по статусу"
          allowClear
          options={statusOptions}
          value={selectedStatus}
          onChange={(value) => {
            setSelectedStatus(value);
            setPage(1);
          }}
          style={{ width: 220 }}
        />
      </Space>

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить подзадачи">
        <Table<MySubTaskDto>
          rowKey="id"
          columns={columns}
          dataSource={pagedList?.items}
          loading={isLoading}
          locale={{ emptyText: <Empty description="У вас нет назначенных подзадач" /> }}
          onRow={(record) => ({
            onClick: () => navigate(`/tasks/${record.taskId}`, { state: { openSubTasksTab: true } }),
            style: { cursor: 'pointer' },
          })}
          pagination={{
            current: page,
            pageSize,
            total: pagedList?.totalCount,
            onChange: (p, ps) => {
              setPage(p);
              setPageSize(ps);
            },
          }}
        />
      </AsyncBoundary>

      <ReassignSubTaskModal
        open={!!reassignTarget}
        subTask={reassignTarget}
        onClose={() => setReassignTarget(null)}
      />
    </div>
  );
}
