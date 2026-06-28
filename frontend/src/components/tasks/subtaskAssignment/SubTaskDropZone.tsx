import { useDroppable } from '@dnd-kit/core';
import { Card, Select, DatePicker, Tag, Button, Tooltip, Typography, Space, Input } from 'antd';
import { DeleteOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import type { AttachmentDto } from '../../../api/types';
import type { DraftItem } from './types';
import FileMetaTags from './FileMetaTags';
import { brand } from '../../../theme/tokens';

const { RangePicker } = DatePicker;

interface UserOption {
  value: string;
  label: string;
}

interface SubTaskDropZoneProps {
  draft: DraftItem;
  userOptions: UserOption[];
  usersLoading: boolean;
  fileById: Map<string, AttachmentDto>;
  disabledDate: (d: Dayjs) => boolean;
  onChange: (patch: Partial<DraftItem>) => void;
  onRemoveFile: (attachmentId: string) => void;
  onRemove: () => void;
}

// Drop-зона = подзадача. У новой (id == null) название редактируемо; у существующей — фикс из шаблона.
export default function SubTaskDropZone({
  draft, userOptions, usersLoading, fileById, disabledDate, onChange, onRemoveFile, onRemove,
}: SubTaskDropZoneProps) {
  const { setNodeRef, isOver } = useDroppable({ id: draft.clientKey });

  return (
    <div ref={setNodeRef}>
      <Card
        size="small"
        style={{
          borderColor: isOver ? brand.green500 : undefined,
          background: isOver ? brand.green50 : undefined,
        }}
        title={
          draft.id ? (
            <Typography.Text strong>{draft.title}</Typography.Text>
          ) : (
            <Input
              size="small"
              placeholder="Название новой подзадачи"
              value={draft.title}
              onChange={(e) => onChange({ title: e.target.value })}
            />
          )
        }
        extra={
          <Button type="text" size="small" danger icon={<DeleteOutlined />} title="Удалить подзадачу" onClick={onRemove} />
        }
      >
        <Space direction="vertical" size={8} style={{ width: '100%' }}>
          <Select
            style={{ width: '100%' }}
            size="small"
            placeholder="Исполнитель"
            value={draft.assigneeId || undefined}
            options={userOptions}
            loading={usersLoading}
            showSearch
            optionFilterProp="label"
            onChange={(v) => onChange({ assigneeId: v })}
          />
          <RangePicker
            style={{ width: '100%' }}
            size="small"
            format="DD.MM.YYYY"
            placeholder={['Начало', 'Конец']}
            disabledDate={disabledDate}
            value={[draft.startDate ? dayjs(draft.startDate) : null, draft.deadline ? dayjs(draft.deadline) : null]}
            onChange={(dates) =>
              onChange({
                startDate: dates?.[0] ? dates[0].format('YYYY-MM-DD') : null,
                deadline: dates?.[1] ? dates[1].format('YYYY-MM-DD') : null,
              })
            }
          />
          <div style={{ minHeight: 26 }}>
            {draft.attachmentIds.length === 0 ? (
              <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                Перетащите файлы сюда
              </Typography.Text>
            ) : (
              draft.attachmentIds.map((aid) => {
                const f = fileById.get(aid);
                return (
                  <Tag
                    key={aid}
                    closable
                    onClose={() => onRemoveFile(aid)}
                    style={{ display: 'inline-flex', alignItems: 'center', gap: 4, maxWidth: '100%', marginBottom: 4 }}
                  >
                    {f && <FileMetaTags file={f} />}
                    <Tooltip title={f?.originalName ?? aid}>
                      <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', minWidth: 0 }}>
                        {f?.originalName ?? aid}
                      </span>
                    </Tooltip>
                  </Tag>
                );
              })
            )}
          </div>
        </Space>
      </Card>
    </div>
  );
}
