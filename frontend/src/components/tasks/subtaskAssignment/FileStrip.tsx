import type { MouseEvent } from 'react';
import { Typography } from 'antd';
import DraggableFileChip from './DraggableFileChip';
import type { AttachmentDto } from '../../../api/types';

interface FileStripProps {
  files: AttachmentDto[];
  selectedIds: Set<string>;
  onDownload: (id: string, name: string) => void;
  onSelect: (fileId: string, event: MouseEvent) => void;
}

// Лента всех файлов задачи — источник перетаскивания. Загрузка своих файлов недоступна.
export default function FileStrip({ files, selectedIds, onDownload, onSelect }: FileStripProps) {
  if (files.length === 0) {
    return <Typography.Text type="secondary">К задаче не прикреплено файлов.</Typography.Text>;
  }

  return (
    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }}>
      {files.map((f) => (
        <DraggableFileChip
          key={f.id}
          file={f}
          selected={selectedIds.has(f.id)}
          onDownload={onDownload}
          onSelect={onSelect}
        />
      ))}
    </div>
  );
}
