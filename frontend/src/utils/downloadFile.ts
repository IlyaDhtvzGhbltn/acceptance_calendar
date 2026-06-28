import { downloadAttachment } from '../api/attachments';

// Единая точка «сохранить как»: готовый Blob → файл под именем через временный object URL.
export function saveBlob(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  URL.revokeObjectURL(url);
}

// Скачивание вложения по id с исходным именем. Бросает при ошибке — вызывающий показывает уведомление.
export async function downloadFile(id: string, name: string): Promise<void> {
  saveBlob(await downloadAttachment(id), name);
}
