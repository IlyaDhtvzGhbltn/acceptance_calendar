import { Alert, Button, Empty, Skeleton } from 'antd';
import { ReloadOutlined } from '@ant-design/icons';
import type { ReactNode } from 'react';

interface AsyncBoundaryProps {
  isError?: boolean;
  onRetry?: () => void;
  errorTitle?: string;
  // Состояния списка опциональны: таблицы оставляют свои loading/empty,
  // передавая только ветку ошибки; кастомные списки используют все четыре.
  isLoading?: boolean;
  loadingRows?: number;
  isEmpty?: boolean;
  empty?: ReactNode; // контекстный пустой блок (текст + CTA)
  children: ReactNode;
}

export default function AsyncBoundary({
  isError,
  onRetry,
  errorTitle = 'Не удалось загрузить данные',
  isLoading,
  loadingRows = 4,
  isEmpty,
  empty,
  children,
}: AsyncBoundaryProps) {
  if (isError) {
    return (
      <Alert
        type="error"
        showIcon
        message={errorTitle}
        description="Проверьте соединение и повторите попытку."
        action={
          onRetry && (
            <Button size="small" icon={<ReloadOutlined />} onClick={() => onRetry()}>
              Повторить
            </Button>
          )
        }
      />
    );
  }
  if (isLoading) {
    return <Skeleton active paragraph={{ rows: loadingRows }} />;
  }
  if (isEmpty) {
    return <>{empty ?? <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} />}</>;
  }
  return <>{children}</>;
}
