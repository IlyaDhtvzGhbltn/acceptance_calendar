import { useMemo, useState } from 'react';
import { Button, Table, Tag, Space, Typography, Popconfirm, Tooltip, App } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import { useDocumentTypes, useDeleteDocumentType } from '../hooks/useDocumentTypes';
import { getApiErrorMessage } from '../utils/apiError';
import CreateDocumentTypeModal from '../components/documentTypes/CreateDocumentTypeModal';
import EditDocumentTypeModal from '../components/documentTypes/EditDocumentTypeModal';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';
import { status } from '../theme/tokens';
import { tintedTagStyle } from '../theme/statusTag';
import type { DocumentTypeDto } from '../api/types';

interface FlagDef {
  key: keyof DocumentTypeDto;
  short: string;
  full: string;
  color: string;
}

const kindFlags: FlagDef[] = [
  { key: 'usedInModernization', short: 'Модерн.', full: 'Модернизация', color: status.blue },
  { key: 'usedInMaintenance', short: 'Сопров.', full: 'Сопровождение', color: status.green },
  { key: 'usedInMaintenanceAdaptive', short: 'Адапт.', full: 'Адаптационное сопровождение', color: status.violet2 },
];

// Цвет роли совпадает с тегом роли (roleTagColors) — связь «нужно роли X» читается одним оттенком.
const roleFlags: FlagDef[] = [
  { key: 'requiredForAnalyst', short: 'Аналитик', full: 'Аналитик', color: status.teal },
  { key: 'requiredForSre', short: 'Надёжн.', full: 'Инженер надёжности', color: status.orange },
  { key: 'requiredForReleaseManager', short: 'Релизы', full: 'Менеджер релизов', color: status.amber },
];

function FlagTags({ record, defs }: { record: DocumentTypeDto; defs: FlagDef[] }) {
  const active = defs.filter((d) => record[d.key]);
  if (active.length === 0) return <Typography.Text type="secondary">—</Typography.Text>;
  return (
    <Space size={4} wrap>
      {active.map((d) => (
        <Tooltip key={d.key} title={d.full}>
          <Tag style={{ ...tintedTagStyle(d.color), marginInlineEnd: 0 }}>{d.short}</Tag>
        </Tooltip>
      ))}
    </Space>
  );
}

export default function DocumentTypesPage() {
  const { message } = App.useApp();
  const [createOpen, setCreateOpen] = useState(false);
  const [editDocument, setEditDocument] = useState<DocumentTypeDto | null>(null);

  const { data, isLoading, isError, refetch } = useDocumentTypes();
  const deleteDocumentType = useDeleteDocumentType();

  const documents = data?.data ?? [];
  const nextOrderNumber = useMemo(
    () => (documents.length ? Math.max(...documents.map((d) => d.orderNumber)) + 1 : 1),
    [documents],
  );

  const handleDelete = async (id: string) => {
    try {
      await deleteDocumentType.mutateAsync(id);
      message.success('Документ удалён');
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка удаления документа'));
    }
  };

  const columns: ColumnsType<DocumentTypeDto> = [
    {
      title: '№',
      dataIndex: 'orderNumber',
      key: 'orderNumber',
      width: 64,
      sorter: (a, b) => a.orderNumber - b.orderNumber,
      defaultSortOrder: 'ascend',
    },
    {
      title: 'Наименование',
      dataIndex: 'name',
      key: 'name',
      ellipsis: { showTitle: false },
      render: (name: string) => <Tooltip title={name}>{name}</Tooltip>,
    },
    {
      title: 'Применимость (тип ГК)',
      key: 'applicability',
      width: 240,
      render: (_, record) => <FlagTags record={record} defs={kindFlags} />,
    },
    {
      title: 'Требуется для роли',
      key: 'requiredFor',
      width: 220,
      render: (_, record) => <FlagTags record={record} defs={roleFlags} />,
    },
    {
      title: 'Активен',
      dataIndex: 'isActive',
      key: 'isActive',
      width: 96,
      render: (isActive: boolean) => <Tag style={tintedTagStyle(isActive ? status.green : status.neutral)}>{isActive ? 'Да' : 'Нет'}</Tag>,
    },
    {
      title: 'Действия',
      key: 'actions',
      width: 210,
      render: (_, record) => (
        <Space>
          <Button type="link" icon={<EditOutlined />} onClick={() => setEditDocument(record)}>
            Изменить
          </Button>
          <Popconfirm
            title="Удалить документ?"
            description="Это действие необратимо"
            onConfirm={() => handleDelete(record.id)}
            okText="Удалить"
            cancelText="Отмена"
          >
            <Button type="link" danger icon={<DeleteOutlined />}>
              Удалить
            </Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div>
      <PageHeader title="Справочник документов" breadcrumb={[{ title: 'Справочник документов' }]} />

      <Space style={{ marginBottom: 16 }}>
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
          Добавить документ
        </Button>
      </Space>

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить справочник">
        <Table<DocumentTypeDto>
          rowKey="id"
          columns={columns}
          dataSource={documents}
          loading={isLoading}
          pagination={false}
          scroll={{ x: 1100 }}
        />
      </AsyncBoundary>

      <CreateDocumentTypeModal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        nextOrderNumber={nextOrderNumber}
      />
      <EditDocumentTypeModal
        open={editDocument !== null}
        documentType={editDocument}
        onClose={() => setEditDocument(null)}
      />
    </div>
  );
}
