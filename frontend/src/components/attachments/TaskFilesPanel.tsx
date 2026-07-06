import { useMemo, useState } from 'react';
import { Table, Button, Space, Popconfirm, Typography, Select, Tag, App } from 'antd';
import { UploadOutlined, DeleteOutlined, DownloadOutlined, EyeOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import type { AttachmentDto } from '../../api/types';
import {
  useTaskChainFiles,
  useDeleteAttachment,
  useSetAttachmentDocumentType,
} from '../../hooks/useAttachments';
import { useDocumentTypes } from '../../hooks/useDocumentTypes';
import { downloadFile } from '../../utils/downloadFile';
import { formatFileSize } from '../../utils/formatFileSize';
import { formatMoscowDateTime } from '../../utils/dateUtils';
import { fileVersionKey } from '../../utils/fileVersionKey';
import { isApplicableToKind } from '../../utils/documentTypes';
import { status } from '../../theme/tokens';
import { tintedTagStyle } from '../../theme/statusTag';
import TaskFileUploadModal from './TaskFileUploadModal';
import FilesDownloadToolbar from './FilesDownloadToolbar';
import FileViewerModal from './FileViewerModal';

interface TaskFilesPanelProps {
  taskId: string;
  contractKind?: string;
  canUpload: boolean;
  canDelete: boolean;
  // Переназначение типа существующего файла — МП/Админ (PATCH). РП задаёт тип при загрузке.
  canSetDocumentType?: boolean;
}

interface ReworkGroup {
  reworkNumber: number;
  label: string;
  files: AttachmentDto[];
}

// Ключ цепочки версий: тип документа, иначе нормализованное имя. Должен совпадать с бэком
// (`DocumentTypeId ?? AttachmentVersionKey.NormalizeFileName(...)`), иначе нумерация версий разойдётся.
function chainKey(file: AttachmentDto): string {
  return file.documentTypeId ?? fileVersionKey(file.originalName);
}

// Группировка ленты цепочки по кругу доработки (Исходная приёмка/Доработка N) — основная ось.
function groupByRework(files: AttachmentDto[]): ReworkGroup[] {
  const byRework = new Map<number, ReworkGroup>();
  for (const file of files) {
    const reworkNumber = file.reworkNumber ?? 0;
    let group = byRework.get(reworkNumber);
    if (!group) {
      group = { reworkNumber, label: file.reworkLabel ?? 'Исходная приёмка', files: [] };
      byRework.set(reworkNumber, group);
    }
    group.files.push(file);
  }
  return [...byRework.values()].sort((a, b) => a.reworkNumber - b.reworkNumber);
}

// Файлы всей цепочки доработок: секции по кругу (Исходная/Доработка N), внутри — две группы
// (РП/менеджер) с версиями. Прошлые круги read-only (правка только в своей задаче, как на бэке);
// версия и круг вычислены на бэке.
export default function TaskFilesPanel({
  taskId,
  contractKind,
  canUpload,
  canDelete,
  canSetDocumentType = false,
}: TaskFilesPanelProps) {
  const { message } = App.useApp();
  const { data, isLoading } = useTaskChainFiles(taskId);
  const deleteAttachment = useDeleteAttachment();
  const setDocumentType = useSetAttachmentDocumentType();
  const { data: docTypesData } = useDocumentTypes(canSetDocumentType);
  const [uploadOpen, setUploadOpen] = useState(false);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const [viewerOpen, setViewerOpen] = useState(false);
  const [selectedAttachment, setSelectedAttachment] = useState<AttachmentDto | null>(null);

  const files = useMemo(() => data?.data ?? [], [data]);
  const groups = useMemo(() => groupByRework(files), [files]);

  const toItem = (f: AttachmentDto) => ({ id: f.id, name: f.originalName });
  const allFiles = files.map(toItem);
  const selectedFiles = files.filter((f) => selectedIds.has(f.id)).map(toItem);

  // Лента рисуется множеством таблиц (круги × РП/менеджер × развёрнутые старые версии), делящих
  // один набор выбора: rowSelection отдаёт ключи только своей таблицы — сбрасываем их и пишем новые.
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

  const optionsForRecord = (record: AttachmentDto) =>
    record.documentTypeId && !typeOptions.some((o) => o.value === record.documentTypeId)
      ? [...typeOptions, { value: record.documentTypeId, label: record.documentTypeName ?? '—' }]
      : typeOptions;

  const handleSetType = async (attachmentId: string, documentTypeId: string | null) => {
    try {
      await setDocumentType.mutateAsync({ id: attachmentId, taskId, documentTypeId });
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

  const handleDelete = async (record: AttachmentDto) => {
    try {
      await deleteAttachment.mutateAsync({ id: record.id, ownerType: 'Task', ownerId: record.ownerId });
      message.success('Файл удалён');
    } catch {
      message.error('Ошибка удаления файла');
    }
  };

  const handleViewFile = (attachment: AttachmentDto) => {
    setSelectedAttachment(attachment);
    setViewerOpen(true);
  };



  // Файл текущей задачи можно редактировать (тип/удаление); файлы прошлых кругов — только смотреть.
  const isCurrentTask = (record: AttachmentDto) => record.ownerId === taskId;

  const columns: ColumnsType<AttachmentDto> = [
    {
      title: 'Версия',
      key: 'version',
      width: 130,
      render: (_: unknown, record: AttachmentDto) => (
        <Space size={4}>
          <Tag style={tintedTagStyle(status.blue)}>v{record.roundVersion ?? 1}</Tag>
          {(record.iterationNumber ?? 1) > 1 && <Tag>согл. {record.iterationNumber}</Tag>}
        </Space>
      ),
    },
    {
      title: 'Имя файла',
      dataIndex: 'originalName',
      key: 'originalName',
    },
    {
      title: 'Просмотр',
      key: 'view',
      width: 80,
      render: (_: unknown, record: AttachmentDto) => (
        <Button
          type="text"
          size="small"
          icon={<EyeOutlined />}
          onClick={() => handleViewFile(record)}
          title="Просмотр файла"
        />
      ),
    },
    {
      title: 'Тип документа',
      key: 'documentType',
      render: (_: unknown, record: AttachmentDto) =>
        canSetDocumentType && isCurrentTask(record) ? (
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
    },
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
          {canDelete && isCurrentTask(record) && (
            <Popconfirm
              title="Удалить файл?"
              onConfirm={() => handleDelete(record)}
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

  const renderGroup = (groupFiles: AttachmentDto[]) => {
    const latest = groupFiles.filter((f) => f.isLatestVersion);
    const older = groupFiles.filter((f) => !f.isLatestVersion);
    const latestIds = latest.map((f) => f.id);

    return (
      <Table<AttachmentDto>
        rowKey="id"
        columns={columns}
        dataSource={latest}
        loading={isLoading}
        pagination={false}
        size="small"
        rowSelection={{
          selectedRowKeys: latestIds.filter((id) => selectedIds.has(id)),
          onChange: (keys) => mergeSelection(latestIds, keys.map(String)),
        }}
        expandable={{
          rowExpandable: (record) => older.some((f) => chainKey(f) === chainKey(record)),
          expandedRowRender: (record) => {
            const olderRows = older
              .filter((f) => chainKey(f) === chainKey(record))
              .sort((a, b) => (b.roundVersion ?? 0) - (a.roundVersion ?? 0));
            const olderIds = olderRows.map((f) => f.id);
            return (
              <Table<AttachmentDto>
                rowKey="id"
                columns={columns}
                dataSource={olderRows}
                pagination={false}
                size="small"
                showHeader={false}
                rowSelection={{
                  selectedRowKeys: olderIds.filter((id) => selectedIds.has(id)),
                  onChange: (keys) => mergeSelection(olderIds, keys.map(String)),
                }}
              />
            );
          },
        }}
      />
    );
  };

  const renderReworkGroup = (group: ReworkGroup) => {
    const rpFiles = group.files.filter((f) => f.uploaderRole === 'RP');
    const mpFiles = group.files.filter((f) => f.uploaderRole !== 'RP');

    return (
      <div key={group.reworkNumber} style={{ marginBottom: 24 }}>
        <Typography.Title level={5} style={{ marginBottom: 12 }}>
          {group.label}
        </Typography.Title>
        {rpFiles.length > 0 && (
          <div style={{ marginBottom: 12 }}>
            <Typography.Text strong>Документы РП</Typography.Text>
            {renderGroup(rpFiles)}
          </div>
        )}
        {mpFiles.length > 0 && (
          <div>
            <Typography.Text strong>Файлы менеджера</Typography.Text>
            {renderGroup(mpFiles)}
          </div>
        )}
      </div>
    );
  };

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

      {files.length === 0 && !isLoading && (
        <Typography.Text type="secondary">Файлы не загружены</Typography.Text>
      )}

      <FilesDownloadToolbar allFiles={allFiles} selectedFiles={selectedFiles} />

      {groups.map(renderReworkGroup)}

      <TaskFileUploadModal
        open={uploadOpen}
        taskId={taskId}
        contractKind={contractKind}
        onClose={() => setUploadOpen(false)}
      />

      <FileViewerModal
        attachment={selectedAttachment}
        open={viewerOpen}
        onClose={() => {
          setViewerOpen(false);
          setSelectedAttachment(null);
        }}
        canEdit={!!(canUpload && selectedAttachment && selectedAttachment.ownerId === taskId)}
        documentServerUrl={import.meta.env.VITE_ONLYOFFICE_URL || 'http://localhost:8080'}
      />
    </div>
  );
}
