import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button, Table, Tag, Select, Space, theme } from 'antd';
import { PlusOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { ContractDto } from '../api/types';
import { useContracts } from '../hooks/useContracts';
import { useAuthStore } from '../stores/authStore';
import { contractKindLabels, contractStatusLabels, contractStatusTones } from '../constants/labels';
import StatusTag from '../components/common/StatusTag';
import { tone, type Tone } from '../theme/tokens';
import { formatMoscowDateTime } from '../utils/dateUtils';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';

// Тип ГК — мягкий tinted-чип из палитры макета (как статус, но без точки-индикатора).
const kindTones: Record<string, Tone> = {
  Modernization: tone.blue,
  Maintenance: tone.green,
  MaintenanceAdaptive: tone.purple,
};

const kindOptions = Object.entries(contractKindLabels).map(([value, label]) => ({ value, label }));
const statusOptions = Object.entries(contractStatusLabels).map(([value, label]) => ({ value, label }));

export default function ContractsListPage() {
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);
  const { token } = theme.useToken();

  const [selectedStatus, setSelectedStatus] = useState<string | undefined>();
  const [selectedKind, setSelectedKind] = useState<string | undefined>();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);

  const { data, isLoading, isError, refetch } = useContracts({
    status: selectedStatus,
    kind: selectedKind,
    page,
    pageSize,
  });
  const pagedList = data?.data;

  const canCreate = user?.role === 'RP' || user?.role === 'Admin';
  const showOwner = user?.role === 'MP' || user?.role === 'Admin';

  const columns: ColumnsType<ContractDto> = [
    {
      title: 'Номер',
      dataIndex: 'number',
      key: 'number',
      render: (number: string) => (
        <span style={{ color: token.colorLink, fontWeight: 600 }}>{number}</span>
      ),
    },
    {
      title: 'Система',
      dataIndex: 'systemName',
      key: 'systemName',
    },
    {
      title: 'Тип',
      dataIndex: 'kind',
      key: 'kind',
      render: (kind: string) => {
        const t = kindTones[kind] ?? tone.neutral;
        return (
          <Tag style={{ color: t.fg, background: t.bg, borderColor: 'transparent' }}>
            {contractKindLabels[kind] ?? kind}
          </Tag>
        );
      },
    },
    {
      title: 'Статус',
      dataIndex: 'status',
      key: 'status',
      render: (status: string) => (
        <StatusTag tone={contractStatusTones[status]} label={contractStatusLabels[status] ?? status} />
      ),
    },
    ...(showOwner
      ? [
          {
            title: 'Владелец',
            dataIndex: 'ownerName',
            key: 'ownerName',
            render: (ownerName: string) => (
              <span style={{ color: token.colorTextSecondary }}>{ownerName}</span>
            ),
          } as const,
        ]
      : []),
    {
      title: 'Этапов',
      dataIndex: 'stagesCount',
      key: 'stagesCount',
      render: (stagesCount: number) => (
        <span style={{ color: token.colorTextSecondary }}>{stagesCount}</span>
      ),
    },
    {
      title: 'Дата создания',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (createdAt: string) => (
        <span style={{ color: token.colorTextDescription, fontSize: 13 }}>
          {formatMoscowDateTime(createdAt)}
        </span>
      ),
    },
  ];

  return (
    <div className="num-tabular">
      <PageHeader title="Контракты" breadcrumb={[{ title: 'Контракты' }]} />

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
          style={{ width: 200 }}
        />
        <Select
          placeholder="Фильтр по типу"
          allowClear
          options={kindOptions}
          value={selectedKind}
          onChange={(value) => {
            setSelectedKind(value);
            setPage(1);
          }}
          style={{ width: 200 }}
        />
        {canCreate && (
          <Button
            type="primary"
            icon={<PlusOutlined />}
            onClick={() => navigate('/contracts/new')}
          >
            Создать ГК
          </Button>
        )}
      </Space>

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить контракты">
        <Table<ContractDto>
          size="small"
          rowKey="id"
          columns={columns}
          dataSource={pagedList?.items}
          loading={isLoading}
          onRow={(record) => ({
            onClick: () => navigate(`/contracts/${record.id}`),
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
    </div>
  );
}
