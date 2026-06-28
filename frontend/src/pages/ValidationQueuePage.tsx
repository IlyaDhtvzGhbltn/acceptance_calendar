import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Table, Button, Space } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { CheckOutlined, CloseOutlined, EyeOutlined } from '@ant-design/icons';
import { useTasks } from '../hooks/useTasks';
import { formatMoscowDateTime } from '../utils/dateUtils';
import RejectTaskModal from '../components/tasks/RejectTaskModal';
import ApproveTaskModal from '../components/tasks/ApproveTaskModal';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';
import type { TaskDto } from '../api/types';

export default function ValidationQueuePage() {
  const navigate = useNavigate();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [rejectTaskId, setRejectTaskId] = useState<string | null>(null);
  const [approveTaskId, setApproveTaskId] = useState<string | null>(null);

  const { data, isLoading, isError, refetch } = useTasks({
    status: 'PendingValidation',
    page,
    pageSize,
  });

  const pagedList = data?.data;

  // Если МП создал задачу сразу с датами — предзаполним их в модалке согласования.
  const approveTaskRecord = pagedList?.items.find((t) => t.id === approveTaskId);

  const columns: ColumnsType<TaskDto> = [
    {
      title: 'ГК номер',
      dataIndex: 'contractNumber',
      key: 'contractNumber',
      render: (text: string, record: TaskDto) => (
        <Link to={`/contracts/${record.contractId}`}>{text}</Link>
      ),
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
      title: 'Создатель',
      dataIndex: 'createdByName',
      key: 'createdByName',
    },
    {
      // Сервер отдаёт очередь FIFO (старые сверху) сквозь все страницы — клиентская сортировка не нужна.
      title: 'В очереди с',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (val: string) => formatMoscowDateTime(val),
    },
    {
      title: 'Действия',
      key: 'actions',
      width: 300,
      // Согласование назначает даты, поэтому открывает модалку, а не одобряет мгновенно.
      render: (_: unknown, record: TaskDto) => (
        <Space>
          <Button size="small" icon={<EyeOutlined />} onClick={() => navigate(`/tasks/${record.id}`)}>
            Открыть
          </Button>
          <Button
            type="primary"
            size="small"
            icon={<CheckOutlined />}
            onClick={() => setApproveTaskId(record.id)}
          >
            Согласовать
          </Button>
          <Button
            danger
            size="small"
            icon={<CloseOutlined />}
            onClick={() => setRejectTaskId(record.id)}
          >
            Отклонить
          </Button>
        </Space>
      ),
    },
  ];

  return (
    <div>
      <PageHeader title="Очередь валидаций" breadcrumb={[{ title: 'Очередь валидаций' }]} />
      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить очередь">
        <Table<TaskDto>
          columns={columns}
          dataSource={pagedList?.items ?? []}
          rowKey="id"
          loading={isLoading}
          pagination={{
            current: page,
            pageSize,
            total: pagedList?.totalCount ?? 0,
            showSizeChanger: true,
            onChange: (p, ps) => {
              setPage(p);
              setPageSize(ps);
            },
          }}
        />
      </AsyncBoundary>

      {rejectTaskId && (
        <RejectTaskModal
          open={!!rejectTaskId}
          taskId={rejectTaskId}
          onClose={() => {
            setRejectTaskId(null);
            refetch();
          }}
        />
      )}

      {approveTaskId && (
        <ApproveTaskModal
          open={!!approveTaskId}
          taskId={approveTaskId}
          contractNumber={approveTaskRecord?.contractNumber ?? ''}
          initialStartDate={approveTaskRecord?.plannedStartDate}
          initialEndDate={approveTaskRecord?.plannedEndDate}
          desiredStartDate={approveTaskRecord?.desiredStartDate}
          desiredEndDate={approveTaskRecord?.desiredEndDate}
          onClose={() => {
            setApproveTaskId(null);
            refetch();
          }}
        />
      )}
    </div>
  );
}
