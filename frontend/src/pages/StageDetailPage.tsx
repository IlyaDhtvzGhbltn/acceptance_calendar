import { useParams, useNavigate, Link } from 'react-router-dom';
import { Tabs, Descriptions, Tag, Table } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { useStage } from '../hooks/useStages';
import { useTasksByStage } from '../hooks/useTasks';
import { useAuthStore } from '../stores/authStore';
import { formatDate, formatMoscowDateTime } from '../utils/dateUtils';
import PageHeader from '../components/common/PageHeader';
import DetailQueryBoundary from '../components/common/DetailQueryBoundary';
import AsyncBoundary from '../components/common/AsyncBoundary';
import TaskStatusTag from '../components/tasks/TaskStatusTag';
import AttachmentsPanel from '../components/attachments/AttachmentsPanel';
import { status } from '../theme/tokens';
import { tintedTagStyle } from '../theme/statusTag';
import type { TaskDto } from '../api/types';

export default function StageDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);

  const { data, isLoading, error } = useStage(id ?? '');
  const {
    data: tasksData,
    isLoading: tasksLoading,
    isError: tasksError,
    refetch: refetchTasks,
  } = useTasksByStage(id ?? '');

  if (isLoading || error || !data?.data) {
    return (
      <DetailQueryBoundary
        isLoading={isLoading}
        error={error}
        notFoundTitle="Этап не найден"
        accessSubtitle="У вас нет прав для просмотра этого этапа"
        errorSubtitle="Не удалось загрузить данные этапа"
      />
    );
  }
  const stage = data.data;

  const tasks = tasksData?.data ?? [];

  // Документы этапа (ТЗ/ПН) загружают РП-владелец ГК, МП и Админ; удаляют МП/Админ.
  const isMpOrAdmin = user?.role === 'MP' || user?.role === 'Admin';
  const canUpload = isMpOrAdmin || (user?.role === 'RP' && user.id === stage.contractOwnerId);

  const taskColumns: ColumnsType<TaskDto> = [
    {
      title: 'Плановые даты',
      key: 'dates',
      render: (_, record) => `${formatDate(record.plannedStartDate)} — ${formatDate(record.plannedEndDate)}`,
    },
    {
      title: 'Статус',
      dataIndex: 'status',
      key: 'status',
      render: (status: string) => <TaskStatusTag status={status} />,
    },
    {
      title: 'Создал',
      dataIndex: 'createdByName',
      key: 'createdByName',
    },
    {
      title: 'Создана',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (date: string) => formatMoscowDateTime(date),
    },
  ];

  const tabItems = [
    {
      key: 'tasks',
      label: 'Задачи',
      children: (
        <AsyncBoundary isError={tasksError} onRetry={refetchTasks} errorTitle="Не удалось загрузить задачи">
          <Table<TaskDto>
            rowKey="id"
            columns={taskColumns}
            dataSource={tasks}
            loading={tasksLoading}
            pagination={false}
            onRow={(record) => ({
              onClick: () => navigate(`/tasks/${record.id}`),
              style: { cursor: 'pointer' },
            })}
          />
        </AsyncBoundary>
      ),
    },
    {
      key: 'files',
      label: 'Файлы',
      children: (
        <AttachmentsPanel
          ownerType="Stage"
          ownerId={stage.id}
          withKind
          canUpload={canUpload}
          canDelete={isMpOrAdmin}
        />
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title={`Этап ${stage.orderNumber}: ${stage.name}`}
        breadcrumb={[
          { title: 'Контракты', to: '/contracts' },
          { title: `Контракт ${stage.contractNumber}`, to: `/contracts/${stage.contractId}` },
          { title: `Этап ${stage.orderNumber}` },
        ]}
        status={
          <Tag style={tintedTagStyle(stage.isCompleted ? status.green : status.blue)}>
            {stage.isCompleted ? 'Завершён' : 'В работе'}
          </Tag>
        }
      />

      <Descriptions bordered column={1} style={{ marginBottom: 24 }}>
        <Descriptions.Item label="Контракт">
          <Link to={`/contracts/${stage.contractId}`}>
            {stage.contractNumber} — {stage.systemName}
          </Link>
        </Descriptions.Item>
        <Descriptions.Item label="Плановая дата приёмки">
          {formatDate(stage.plannedDate)}
        </Descriptions.Item>
      </Descriptions>

      <Tabs items={tabItems} />
    </div>
  );
}
