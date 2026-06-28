import type { MouseEvent } from 'react';
import { useDraggable } from '@dnd-kit/core';
import { Tag, Button, Tooltip, Typography, theme } from 'antd';
import { DownloadOutlined, HolderOutlined } from '@ant-design/icons';
import type { AttachmentDto } from '../../../api/types';
import FileMetaTags from './FileMetaTags';

interface DraggableFileChipProps {
  file: AttachmentDto;
  selected: boolean;
  onDownload: (id: string, name: string) => void;
  onSelect: (fileId: string, event: MouseEvent) => void;
}

// Файл задачи в ленте: тянется в зону подзадачи (drag — только за ручку, чтобы клик по
// «скачать» не запускал перетаскивание). Клик по чипу выделяет (Ctrl/Shift — множественно).
// Остаётся в ленте после перетаскивания (M2M).
export default function DraggableFileChip({ file, selected, onDownload, onSelect }: DraggableFileChipProps) {
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({ id: file.id });
  const { token } = theme.useToken();

  return (
    <div ref={setNodeRef} style={{ display: 'inline-flex', opacity: isDragging ? 0.4 : 1 }}>
      <Tag
        onClick={(e) => onSelect(file.id, e)}
        style={{
          display: 'inline-flex',
          alignItems: 'center',
          gap: 4,
          maxWidth: 300,
          padding: '2px 6px',
          marginBottom: 6,
          cursor: 'pointer',
          ...(selected
            ? { borderColor: token.colorPrimary, background: token.colorPrimaryBg, boxShadow: `inset 0 0 0 1px ${token.colorPrimary}` }
            : {}),
        }}
      >
        <span
          {...listeners}
          {...attributes}
          style={{ display: 'inline-flex', alignItems: 'center', gap: 4, cursor: 'grab', minWidth: 0 }}
        >
          <HolderOutlined />
          <FileMetaTags file={file} />
          <Tooltip title={file.originalName}>
            <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
              {file.originalName}
            </span>
          </Tooltip>
          {file.documentTypeName && (
            <Typography.Text type="secondary" style={{ fontSize: 11, whiteSpace: 'nowrap' }}>
              · {file.documentTypeName}
            </Typography.Text>
          )}
        </span>
        <Tooltip title="Скачать">
          <Button
            type="text"
            size="small"
            icon={<DownloadOutlined />}
            onClick={(e) => {
              e.stopPropagation();
              onDownload(file.id, file.originalName);
            }}
          />
        </Tooltip>
      </Tag>
    </div>
  );
}
