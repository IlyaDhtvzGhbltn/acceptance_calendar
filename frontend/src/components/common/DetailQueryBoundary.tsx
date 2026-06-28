import { Spin, Result } from 'antd';
import { getApiHttpStatus } from '../../utils/apiError';

interface DetailQueryBoundaryProps {
  isLoading: boolean;
  error: unknown;
  // Тексты в нужном падеже под сущность страницы.
  notFoundTitle: string; // «Контракт не найден»
  accessSubtitle: string; // «У вас нет прав для просмотра этого контракта»
  errorSubtitle: string; // «Не удалось загрузить данные контракта»
}

// Единая заглушка detail-страницы: загрузка / 404 / 403 / ошибка. Вызывающий гейтит
// `if (isLoading || error || !data?.data) return <…>` — это заодно сужает тип сущности ниже.
export default function DetailQueryBoundary({
  isLoading,
  error,
  notFoundTitle,
  accessSubtitle,
  errorSubtitle,
}: DetailQueryBoundaryProps) {
  if (isLoading) {
    return <Spin size="large" style={{ display: 'block', marginTop: 100, textAlign: 'center' }} />;
  }
  if (error) {
    const status = getApiHttpStatus(error);
    if (status === 404) {
      return <Result status="404" title={notFoundTitle} subTitle="Проверьте правильность ссылки" />;
    }
    if (status === 403) {
      return <Result status="403" title="Нет доступа" subTitle={accessSubtitle} />;
    }
    return <Result status="error" title="Ошибка загрузки" subTitle={errorSubtitle} />;
  }
  return <Result status="404" title={notFoundTitle} />;
}
