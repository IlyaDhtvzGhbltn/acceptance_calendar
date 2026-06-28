import { useState } from 'react';
import { Button, Table, Tag, Select, Space } from 'antd';
import { PlusOutlined, EditOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { UserDto } from '../api/types';
import { useUsers } from '../hooks/useUsers';
import { userRoleLabels, roleTagColors } from '../constants/labels';
import { status } from '../theme/tokens';
import { tintedTagStyle } from '../theme/statusTag';
import { formatMoscowDateTime } from '../utils/dateUtils';
import CreateUserModal from '../components/users/CreateUserModal';
import EditUserModal from '../components/users/EditUserModal';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';

const roleOptions = Object.entries(userRoleLabels).map(([value, label]) => ({ value, label }));

export default function UsersPage() {
  const [selectedRole, setSelectedRole] = useState<string | undefined>();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [createOpen, setCreateOpen] = useState(false);
  const [editUser, setEditUser] = useState<UserDto | null>(null);

  const { data, isLoading, isError, refetch } = useUsers({ role: selectedRole, page, pageSize });
  const pagedList = data?.data;

  const columns: ColumnsType<UserDto> = [
    {
      title: 'ФИО',
      dataIndex: 'fullName',
      key: 'fullName',
    },
    {
      title: 'Email',
      dataIndex: 'email',
      key: 'email',
    },
    {
      title: 'Роль',
      dataIndex: 'role',
      key: 'role',
      render: (role: string, record) => (
        <Space size={4}>
          <Tag style={tintedTagStyle(roleTagColors[role])}>
            {userRoleLabels[role] ?? role}
          </Tag>
          {record.isLead && <Tag style={tintedTagStyle(status.amber)}>Лид</Tag>}
        </Space>
      ),
    },
    {
      title: 'Активен',
      dataIndex: 'isActive',
      key: 'isActive',
      render: (isActive: boolean) => (
        <Tag style={tintedTagStyle(isActive ? status.green : status.red)}>
          {isActive ? 'Да' : 'Нет'}
        </Tag>
      ),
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
        <Button
          type="link"
          icon={<EditOutlined />}
          onClick={() => setEditUser(record)}
        >
          Изменить
        </Button>
      ),
    },
  ];

  return (
    <div>
      <PageHeader title="Пользователи" breadcrumb={[{ title: 'Пользователи' }]} />

      <Space style={{ marginBottom: 16 }}>
        <Select
          placeholder="Фильтр по роли"
          allowClear
          options={roleOptions}
          value={selectedRole}
          onChange={(value) => {
            setSelectedRole(value);
            setPage(1);
          }}
          style={{ width: 220 }}
        />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
          Создать пользователя
        </Button>
      </Space>

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить пользователей">
        <Table<UserDto>
          rowKey="id"
          columns={columns}
          dataSource={pagedList?.items}
          loading={isLoading}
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

      <CreateUserModal open={createOpen} onClose={() => setCreateOpen(false)} />
      <EditUserModal open={editUser !== null} user={editUser} onClose={() => setEditUser(null)} />
    </div>
  );
}
