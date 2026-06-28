import { useState } from 'react';
import { Table, Tag, Space, Button, App, theme } from 'antd';
import { PaperClipOutlined } from '@ant-design/icons';
import type { ColumnsType } from 'antd/es/table';
import { downloadFile } from '../../utils/downloadFile';
import { useEvents, useContractEvents } from '../../hooks/useEvents';
import {
  eventOutcomeLabels,
  eventOutcomeTones,
  subTaskSeverityLabels,
  auditEntityTypeLabels,
} from '../../constants/labels';
import StatusTag from './StatusTag';
import { status } from '../../theme/tokens';
import { tintedTagStyle } from '../../theme/statusTag';
import { formatMoscowDateTime } from '../../utils/dateUtils';
import type { EventDto, AttachmentDto } from '../../api/types';

interface EventTimelineProps {
  targetType?: string;
  targetId?: string;
  contractId?: string;
}

// Единый поток событий (вкладка «История»). По contractId агрегирует все
// сущности ГК; иначе — события одной задачи/подзадачи. Источник истины — типизированные исходы (outcome).
export default function EventTimeline({ targetType, targetId, contractId }: EventTimelineProps) {
  const { message } = App.useApp();
  const { token } = theme.useToken();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);

  const singleQuery = useEvents(
    { targetType, targetId, page, pageSize },
    !contractId,
  );
  const contractQuery = useContractEvents(
    contractId ?? '',
    { page, pageSize },
  );

  const activeQuery = contractId ? contractQuery : singleQuery;
  const paged = activeQuery.data?.data;
  const isAggregated = !!contractId;

  const columns: ColumnsType<EventDto> = [
    {
      title: 'Дата',
      dataIndex: 'createdAt',
      key: 'createdAt',
      width: 180,
      render: (val: string) => formatMoscowDateTime(val),
    },
    ...(isAggregated
      ? [
          {
            title: 'Сущность',
            key: 'entity',
            width: 280,
            render: (_: unknown, record: EventDto) => (
              <Space direction="vertical" size={0}>
                <Tag style={tintedTagStyle(status.blue)}>
                  {auditEntityTypeLabels[record.targetType] ?? record.targetType}
                </Tag>
                {record.entityName && (
                  <span style={{ fontSize: 12, color: token.colorTextSecondary }}>{record.entityName}</span>
                )}
              </Space>
            ),
          },
        ]
      : []),
    {
      title: 'Событие',
      key: 'event',
      width: 320,
      render: (_: unknown, record: EventDto) => (
        <Space>
          <StatusTag
            tone={eventOutcomeTones[record.outcome]}
            label={eventOutcomeLabels[record.outcome] ?? record.outcome}
          />
          {record.severity && (
            <Tag>{subTaskSeverityLabels[record.severity] ?? record.severity}</Tag>
          )}
        </Space>
      ),
    },
    {
      title: 'Актор',
      key: 'actor',
      render: (_: unknown, record: EventDto) => (
        <Space>
          <span>{record.actorName}</span>
          {record.actorRole && <Tag>{record.actorRole}</Tag>}
        </Space>
      ),
    },
  ];

  const handleDownload = async (attachment: AttachmentDto) => {
    try {
      await downloadFile(attachment.id, attachment.originalName);
    } catch {
      message.error('Ошибка скачивания файла');
    }
  };

  const expandable = {
    expandedRowRender: (record: EventDto) => (
      <Space direction="vertical" size={4} style={{ margin: 0 }}>
        {record.comment && <span>{record.comment}</span>}
        {(record.attachments?.length ?? 0) > 0 && (
          <Space wrap size={[8, 4]}>
            {record.attachments!.map((attachment) => (
              <Button
                key={attachment.id}
                type="link"
                size="small"
                icon={<PaperClipOutlined />}
                onClick={() => handleDownload(attachment)}
                style={{ padding: 0 }}
              >
                {attachment.originalName}
              </Button>
            ))}
          </Space>
        )}
      </Space>
    ),
    rowExpandable: (record: EventDto) =>
      !!record.comment || (record.attachments?.length ?? 0) > 0,
  };

  return (
    <Table<EventDto>
      columns={columns}
      dataSource={paged?.items ?? []}
      rowKey="id"
      loading={activeQuery.isLoading}
      expandable={expandable}
      pagination={{
        current: paged?.page ?? page,
        pageSize: paged?.pageSize ?? pageSize,
        total: paged?.totalCount ?? 0,
        onChange: (p, ps) => {
          setPage(p);
          setPageSize(ps);
        },
        showSizeChanger: true,
      }}
    />
  );
}
