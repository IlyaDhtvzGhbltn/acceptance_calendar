import type { MessageInstance } from 'antd/es/message/interface';

// Мост между QueryCache (вне дерева React) и message из App.useApp(): статический message
// в AntD v6 не видит ConfigProvider — инстанс прокидывается из компонента под <App> при старте.
let messageApi: MessageInstance | null = null;

export function setQueryErrorNotifier(api: MessageInstance) {
  messageApi = api;
}

export function notifyQueryError(message: string) {
  messageApi?.error(message);
}
