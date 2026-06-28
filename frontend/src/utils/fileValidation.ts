// Зеркало серверного UploadAttachmentCommandValidator (whitelist расширений + лимит 50 МБ).
export const ALLOWED_EXTENSIONS = ['pdf', 'docx', 'doc', 'xlsx', 'xls', 'png', 'jpg', 'jpeg'];
export const MAX_SIZE_BYTES = 50 * 1024 * 1024;

// Клиентская проверка перед буферизацией/загрузкой; возвращает причину отказа или null.
// Тост показывает вызывающий компонент (через App.useApp), чтобы утилита не зависела от antd-контекста.
export function validateFile(file: File): string | null {
  const ext = file.name.split('.').pop()?.toLowerCase() ?? '';
  if (!ALLOWED_EXTENSIONS.includes(ext)) {
    return `Недопустимый формат файла. Разрешены: ${ALLOWED_EXTENSIONS.join(', ')}`;
  }
  if (file.size > MAX_SIZE_BYTES) {
    return 'Файл слишком большой. Максимальный размер: 50 МБ';
  }
  return null;
}
