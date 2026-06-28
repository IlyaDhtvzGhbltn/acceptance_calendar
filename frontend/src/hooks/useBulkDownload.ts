import { useState } from 'react';
import { App } from 'antd';
import { downloadFile } from '../utils/downloadFile';

export interface DownloadItem {
  id: string;
  name: string;
}

// Скачивание набора файлов одной кнопкой — строго последовательно: браузер блокирует
// несколько параллельных программных загрузок. Ошибка любого файла прерывает пачку.
export function useBulkDownload() {
  const { message } = App.useApp();
  const [isDownloading, setIsDownloading] = useState(false);

  const download = async (items: DownloadItem[]) => {
    if (items.length === 0) return;
    setIsDownloading(true);
    try {
      for (const item of items) {
        await downloadFile(item.id, item.name);
      }
    } catch {
      message.error('Ошибка скачивания файлов');
    } finally {
      setIsDownloading(false);
    }
  };

  return { download, isDownloading };
}
