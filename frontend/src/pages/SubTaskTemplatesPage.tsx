import { useState } from 'react';
import { Button, Table, Tag, Select, Space, Popconfirm, App } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import { useSubTaskTemplates, useDeleteTemplate } from '../hooks/useSubTaskTemplates';
import { subTaskRoleLabels, roleTagColors } from '../constants/labels';
import { status } from '../theme/tokens';
import { tintedTagStyle } from '../theme/statusTag';
import { formatMoscowDateTime } from '../utils/dateUtils';
import { getApiErrorMessage } from '../utils/apiError';
import CreateTemplateModal from '../components/subtaskTemplates/CreateTemplateModal';
import EditTemplateModal from '../components/subtaskTemplates/EditTemplateModal';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';
import type { SubTaskTemplateDto } from '../api/types';

const roleOptions = Object.entries(subTaskRoleLabels).map(([value, label]) => ({ value, label }));

export default function SubTaskTemplatesPage() {
  const { message } = App.useApp();
  const [selectedRole, setSelectedRole] = useState<string | undefined>();
  const [createOpen, setCreateOpen] = useState(false);
  const [editTemplate, setEditTemplate] = useState<SubTaskTemplateDto | null>(null);

  const { data, isLoading, isError, refetch } = useSubTaskTemplates(selectedRole);
  const deleteTemplate = useDeleteTemplate();

  const handleDelete = async (id: string) => {
    try {
      await deleteTemplate.mutateAsync(id);
      message.success('Шаблон удалён');
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка удаления шаблона'));
    }
  };

  const columns: ColumnsType<SubTaskTemplateDto> = [
    {
      title: 'Роль',
      dataIndex: 'role',
      key: 'role',
      render: (role: string) => (
        <Tag style={tintedTagStyle(roleTagColors[role])}>
          {subTaskRoleLabels[role] ?? role}
        </Tag>
      ),
    },
    {
      title: 'Заголовок',
      dataIndex: 'title',
      key: 'title',
      render: (title: string, record) => (
        <Space size={4}>
          <span>{title}</span>
          {record.isDefault && <Tag style={tintedTagStyle(status.amber)}>По умолчанию</Tag>}
        </Space>
      ),
    },
    {
      title: 'Создатель',
      dataIndex: 'createdByName',
      key: 'createdByName',
    },
    {
      title: 'Дата создания',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (createdAt: string) => formatMoscowDateTime(createdAt),
    },
    {
      title: 'Действия',
      key: 'actions',
      render: (_, record) => (
        <Space>
          <Button
            type="link"
            icon={<EditOutlined />}
            onClick={() => setEditTemplate(record)}
          >
            Изменить
          </Button>
          {!record.isDefault && (
            <Popconfirm
              title="Удалить шаблон?"
              description="Это действие необратимо"
              onConfirm={() => handleDelete(record.id)}
              okText="Удалить"
              cancelText="Отмена"
            >
              <Button type="link" danger icon={<DeleteOutlined />}>
                Удалить
              </Button>
            </Popconfirm>
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      <PageHeader title="Шаблоны подзадач" breadcrumb={[{ title: 'Шаблоны подзадач' }]} />

      <Space style={{ marginBottom: 16 }}>
        <Select
          placeholder="Фильтр по роли"
          allowClear
          options={roleOptions}
          value={selectedRole}
          onChange={(value) => setSelectedRole(value)}
          style={{ width: 220 }}
        />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
          Создать шаблон
        </Button>
      </Space>

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить шаблоны">
        <Table<SubTaskTemplateDto>
          rowKey="id"
          columns={columns}
          dataSource={data?.data ?? []}
          loading={isLoading}
          pagination={false}
        />
      </AsyncBoundary>

      <CreateTemplateModal open={createOpen} onClose={() => setCreateOpen(false)} />
      <EditTemplateModal
        open={editTemplate !== null}
        template={editTemplate}
        onClose={() => setEditTemplate(null)}
      />
    </div>
  );
}
