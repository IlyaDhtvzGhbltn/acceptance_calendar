import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Table, Tag, Button, Space, Popconfirm, Tooltip, App } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined, FolderOpenOutlined, WarningOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { StageDto } from '../../api/types';
import { useAuthStore } from '../../stores/authStore';
import { useStagesByContract, useDeleteStage } from '../../hooks/useStages';
import { subTaskSeverityColors } from '../../constants/labels';
import { status } from '../../theme/tokens';
import { tintedTagStyle } from '../../theme/statusTag';
import { formatDate } from '../../utils/dateUtils';
import CreateStageModal from './CreateStageModal';
import EditStageModal from './EditStageModal';
import AsyncBoundary from '../common/AsyncBoundary';

interface StagesTabProps {
  contractId: string;
}

export default function StagesTab({ contractId }: StagesTabProps) {
  const { message } = App.useApp();
  const navigate = useNavigate();
  const { data, isLoading, isError, refetch } = useStagesByContract(contractId);
  const deleteStage = useDeleteStage();
  const user = useAuthStore((s) => s.user);
  const canManageStages = user?.role === 'MP' || user?.role === 'Admin';

  const [createOpen, setCreateOpen] = useState(false);
  const [editStage, setEditStage] = useState<StageDto | null>(null);

  const stages = data?.data ?? [];

  const handleDelete = async (id: string) => {
    try {
      await deleteStage.mutateAsync(id);
      message.success('Этап удалён');
    } catch {
      message.error('Ошибка удаления этапа');
    }
  };

  const columns: ColumnsType<StageDto> = [
    {
      title: '#',
      dataIndex: 'orderNumber',
      key: 'orderNumber',
      width: 60,
    },
    {
      title: 'Название',
      dataIndex: 'name',
      key: 'name',
    },
    {
      title: 'Плановая дата',
      dataIndex: 'plannedDate',
      key: 'plannedDate',
      render: (date: string | null) => formatDate(date),
    },
    {
      title: 'Завершён',
      dataIndex: 'isCompleted',
      key: 'isCompleted',
      render: (isCompleted: boolean, record: StageDto) => (
        <Space>
          <Tag style={tintedTagStyle(isCompleted ? status.green : status.blue)}>
            {isCompleted ? 'Да' : 'Нет'}
          </Tag>
          {record.openMinorCommentsCount > 0 && (
            <Tooltip title="Незакрытые мелкие замечания — держат закрытие ГК">
              <Tag icon={<WarningOutlined />} style={tintedTagStyle(subTaskSeverityColors.Minor)}>
                {record.openMinorCommentsCount}
              </Tag>
            </Tooltip>
          )}
        </Space>
      ),
    },
    {
      title: '',
      key: 'open',
      width: 120,
      render: (_: unknown, record: StageDto) => (
        <Button
          type="link"
          icon={<FolderOpenOutlined />}
          onClick={() => navigate(`/stages/${record.id}`)}
        >
          Открыть
        </Button>
      ),
    },
    ...(canManageStages
      ? [
          {
            title: 'Действия',
            key: 'actions',
            render: (_: unknown, record: StageDto) => (
              <Space>
                <Button
                  type="link"
                  icon={<EditOutlined />}
                  onClick={() => setEditStage(record)}
                >
                  Изменить
                </Button>
                <Tooltip title={record.isCompleted ? 'Нельзя удалить завершённый этап' : undefined}>
                  <Popconfirm
                    title="Удалить этап?"
                    onConfirm={() => handleDelete(record.id)}
                    okText="Удалить"
                    cancelText="Отмена"
                    disabled={record.isCompleted}
                  >
                    <Button
                      type="link"
                      danger
                      icon={<DeleteOutlined />}
                      disabled={record.isCompleted}
                    >
                      Удалить
                    </Button>
                  </Popconfirm>
                </Tooltip>
              </Space>
            ),
          } as const,
        ]
      : []),
  ];

  return (
    <div>
      {canManageStages && (
        <Button
          type="primary"
          icon={<PlusOutlined />}
          onClick={() => setCreateOpen(true)}
          style={{ marginBottom: 16 }}
        >
          Добавить этап
        </Button>
      )}

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить этапы">
        <Table<StageDto>
          rowKey="id"
          columns={columns}
          dataSource={stages}
          loading={isLoading}
          pagination={false}
        />
      </AsyncBoundary>

      <CreateStageModal
        open={createOpen}
        contractId={contractId}
        onClose={() => setCreateOpen(false)}
      />
      <EditStageModal
        open={editStage !== null}
        stage={editStage}
        onClose={() => setEditStage(null)}
      />
    </div>
  );
}
