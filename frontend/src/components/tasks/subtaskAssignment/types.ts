// Локальное (несохранённое) состояние одной подзадачи в режиме редактирования раздачи.
// id == null — новая подзадача; clientKey — стабильный ключ для React и drop-зон.
export interface DraftItem {
  clientKey: string;
  id: string | null;
  role: string;
  assigneeId: string;
  title: string;
  startDate: string | null;
  deadline: string | null;
  attachmentIds: string[];
}
