import { useState } from 'react';
import { Table, Button, Space, Popconfirm, Typography, Select, Tag, App } from 'antd';
import { UploadOutlined, DeleteOutlined, DownloadOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { AttachmentDto, AttachmentOwnerType } from '../../api/types';
import {
  useAttachmentsByOwner,
  useDeleteAttachment,
  useSetAttachmentDocumentType,
} from '../../hooks/useAttachments';
import { useDocumentTypes } from '../../hooks/useDocumentTypes';
import { downloadFile } from '../../utils/downloadFile';
import { formatFileSize } from '../../utils/formatFileSize';
import { fileKindLabels } from '../../constants/labels';
import { formatMoscowDateTime } from '../../utils/dateUtils';
import { isApplicableToKind } from '../../utils/documentTypes';
import AttachmentUploadModal from './AttachmentUploadModal';
import FilesDownloadToolbar from './FilesDownloadToolbar';

interface AttachmentsPanelProps {
  ownerType: AttachmentOwnerType;
  ownerId: string;
  // Документы этапа типизированы (ТЗ/ПН) и версионируются; вложения задач/подзадач — нет.
  withKind: boolean;
  canUpload: boolean;
  canDelete: boolean;
  // Для файлов задачи: тип ГК (фильтр применимых типов) и право МП/Админа назначать тип документа.
  contractKind?: string;
  canSetDocumentType?: boolean;
}

export default function AttachmentsPanel({
  ownerType,
  ownerId,
  withKind,
  canUpload,
  canDelete,
  contractKind,
  canSetDocumentType = false,
}: AttachmentsPanelProps) {
  const { message } = App.useApp();
  const { data, isLoading } = useAttachmentsByOwner(ownerType, ownerId);
  const deleteAttachment = useDeleteAttachment();
  const setDocumentType = useSetAttachmentDocumentType();

  // Тип документа применим только к файлам задачи; справочник нужен лишь при праве назначать.
  const showDocumentType = ownerType === 'Task';
  const { data: docTypesData } = useDocumentTypes(canSetDocumentType && showDocumentType);

  const [uploadOpen, setUploadOpen] = useState(false);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());

  const attachments = data?.data ?? [];

  const toItem = (a: AttachmentDto) => ({ id: a.id, name: a.originalName });
  const allFiles = attachments.map(toItem);
  const selectedFiles = attachments.filter((a) => selectedIds.has(a.id)).map(toItem);

  // Группировка по типу рисует несколько таблиц, делящих один набор выбора: при изменении в
  // группе сбрасываем её ключи и добавляем новые (rowSelection отдаёт ключи только своей таблицы).
  const mergeSelection = (groupIds: string[], keys: string[]) =>
    setSelectedIds((prev) => {
      const next = new Set(prev);
      groupIds.forEach((id) => next.delete(id));
      keys.forEach((k) => next.add(k));
      return next;
    });

  const typeOptions = (docTypesData?.data ?? [])
    .filter((dt) => dt.isActive && isApplicableToKind(dt, contractKind))
    .map((dt) => ({ value: dt.id, label: dt.name }));

  // Текущий тип файла может быть неактивен/неприменим — добавляем его, чтобы значение отображалось.
  const optionsForRecord = (record: AttachmentDto) =>
    record.documentTypeId && !typeOptions.some((o) => o.value === record.documentTypeId)
      ? [...typeOptions, { value: record.documentTypeId, label: record.documentTypeName ?? '—' }]
      : typeOptions;

  const handleSetType = async (attachmentId: string, documentTypeId: string | null) => {
    try {
      await setDocumentType.mutateAsync({ id: attachmentId, taskId: ownerId, documentTypeId });
    } catch {
      message.error('Ошибка назначения типа документа');
    }
  };

  const handleDownload = async (attachment: AttachmentDto) => {
    try {
      await downloadFile(attachment.id, attachment.originalName);
    } catch {
      message.error('Ошибка скачивания файла');
    }
  };

  const handleDelete = async (id: string) => {
    try {
      await deleteAttachment.mutateAsync({ id, ownerType, ownerId });
      message.success('Файл удалён');
    } catch {
      message.error('Ошибка удаления файла');
    }
  };

  const columns: ColumnsType<AttachmentDto> = [
    ...(withKind
      ? [
          {
            title: 'Версия',
            dataIndex: 'version',
            key: 'version',
            width: 80,
          } as const,
        ]
      : []),
    {
      title: 'Имя файла',
      dataIndex: 'originalName',
      key: 'originalName',
    },
    ...(showDocumentType
      ? [
          {
            title: 'Тип документа',
            key: 'documentType',
            render: (_: unknown, record: AttachmentDto) =>
              canSetDocumentType ? (
                <Select
                  size="small"
                  style={{ minWidth: 220 }}
                  allowClear
                  showSearch
                  optionFilterProp="label"
                  placeholder="Без типа"
                  value={record.documentTypeId ?? undefined}
                  options={optionsForRecord(record)}
                  onChange={(value) => handleSetType(record.id, value ?? null)}
                  loading={setDocumentType.isPending}
                />
              ) : record.documentTypeName ? (
                <Tag>{record.documentTypeName}</Tag>
              ) : (
                '—'
              ),
          } as const,
        ]
      : []),
    {
      title: 'Размер',
      dataIndex: 'sizeBytes',
      key: 'sizeBytes',
      render: (size: number) => formatFileSize(size),
    },
    {
      title: 'Загрузил',
      dataIndex: 'uploadedByName',
      key: 'uploadedByName',
    },
    {
      title: 'Дата загрузки',
      dataIndex: 'uploadedAt',
      key: 'uploadedAt',
      render: (date: string) => formatMoscowDateTime(date),
    },
    {
      title: 'Действия',
      key: 'actions',
      render: (_: unknown, record: AttachmentDto) => (
        <Space>
          <Button type="link" icon={<DownloadOutlined />} onClick={() => handleDownload(record)}>
            Скачать
          </Button>
          {canDelete && (
            <Popconfirm
              title="Удалить файл?"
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

  const renderTable = (rows: AttachmentDto[]) => {
    const rowIds = rows.map((r) => r.id);
    return (
      <Table<AttachmentDto>
        rowKey="id"
        columns={columns}
        dataSource={rows}
        loading={isLoading}
        pagination={false}
        size="small"
        rowSelection={{
          selectedRowKeys: rowIds.filter((id) => selectedIds.has(id)),
          onChange: (keys) => mergeSelection(rowIds, keys.map(String)),
        }}
      />
    );
  };

  // Для документов этапа группируем по типу (ТЗ/ПН); свободные вложения — единым списком.
  const grouped = withKind
    ? attachments.reduce<Record<string, AttachmentDto[]>>((acc, a) => {
        const key = a.kind ?? 'other';
        (acc[key] ??= []).push(a);
        return acc;
      }, {})
    : null;

  return (
    <div>
      {canUpload && (
        <Button
          type="primary"
          icon={<UploadOutlined />}
          onClick={() => setUploadOpen(true)}
          style={{ marginBottom: 16 }}
        >
          Загрузить файл
        </Button>
      )}

      {attachments.length === 0 && !isLoading && (
        <Typography.Text type="secondary">Файлы не загружены</Typography.Text>
      )}

      <FilesDownloadToolbar allFiles={allFiles} selectedFiles={selectedFiles} />

      {grouped
        ? Object.entries(grouped).map(([kind, rows]) => (
            <div key={kind} style={{ marginBottom: 24 }}>
              <Typography.Title level={5}>{fileKindLabels[kind] ?? kind}</Typography.Title>
              {renderTable(rows)}
            </div>
          ))
        : attachments.length > 0 && renderTable(attachments)}

      <AttachmentUploadModal
        open={uploadOpen}
        ownerType={ownerType}
        ownerId={ownerId}
        withKind={withKind}
        onClose={() => setUploadOpen(false)}
      />
    </div>
  );
}
