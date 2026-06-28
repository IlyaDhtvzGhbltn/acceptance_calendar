import { Button, Space } from 'antd';
import { DownloadOutlined } from '@ant-design/icons';
import { useBulkDownload, type DownloadItem } from '../../hooks/useBulkDownload';

interface FilesDownloadToolbarProps {
  allFiles: DownloadItem[];
  selectedFiles: DownloadItem[];
}

// Общий тулбар скачивания для любой вкладки «Файлы»: «Скачать всё» + «Скачать выбранные».
// Выбор файлов держит вызывающий (rowSelection таблицы / checkable дерева).
export default function FilesDownloadToolbar({ allFiles, selectedFiles }: FilesDownloadToolbarProps) {
  const { download, isDownloading } = useBulkDownload();

  if (allFiles.length === 0) return null;

  return (
    <Space style={{ marginBottom: 12 }}>
      <Button icon={<DownloadOutlined />} loading={isDownloading} onClick={() => download(allFiles)}>
        Скачать всё ({allFiles.length})
      </Button>
      {selectedFiles.length > 0 && (
        <Button
          type="primary"
          icon={<DownloadOutlined />}
          loading={isDownloading}
          onClick={() => download(selectedFiles)}
        >
          Скачать выбранные ({selectedFiles.length})
        </Button>
      )}
    </Space>
  );
}
