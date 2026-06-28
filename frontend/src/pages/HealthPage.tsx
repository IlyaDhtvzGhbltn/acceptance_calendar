import { useQuery } from '@tanstack/react-query';
import { Card, Table, Tag, Alert, Result, Button } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import apiClient from '../api/client';
import { formatMoscowDateTime } from '../utils/dateUtils';
import type { ApiResponse } from '../api/types';
import PageHeader from '../components/common/PageHeader';
import { status as palette } from '../theme/tokens';
import { tintedTagStyle } from '../theme/statusTag';

interface HealthCheck {
  name: string;
  status: string;
  duration: number;
  description: string | null;
}

interface HealthReport {
  status: string;
  totalDuration: number;
  checks: HealthCheck[];
}

// Локализация статусов проверок (бэкенд отдаёт латиницей). default — на неизвестный статус.
const HEALTH_STATUS: Record<string, { label: string; color: string }> = {
  Healthy: { label: 'Работает', color: palette.green },
  Degraded: { label: 'Снижена производительность', color: palette.orange },
  Unhealthy: { label: 'Недоступно', color: palette.red },
};
const healthMeta = (status: string) => HEALTH_STATUS[status] ?? { label: status, color: palette.neutral };
const overallAlertType = (status: string) =>
  status === 'Healthy' ? 'success' : status === 'Degraded' ? 'warning' : 'error';

const columns: ColumnsType<HealthCheck> = [
  { title: 'Сервис', dataIndex: 'name' },
  {
    title: 'Статус',
    dataIndex: 'status',
    render: (status: string) => {
      const meta = healthMeta(status);
      return <Tag style={tintedTagStyle(meta.color)}>{meta.label}</Tag>;
    },
  },
  {
    title: 'Время (мс)',
    dataIndex: 'duration',
    render: (d: number) => d.toFixed(0),
  },
];

export default function HealthPage() {
  const { data, isLoading, isError, refetch, dataUpdatedAt } = useQuery({
    queryKey: ['health'],
    queryFn: async () => {
      const response = await apiClient.get<ApiResponse<HealthReport>>('/api/health');
      return response.data;
    },
    refetchInterval: 30000,
  });

  const report = data?.data;

  return (
    <div>
      <PageHeader title="Состояние системы" breadcrumb={[{ title: 'Состояние системы' }]} />
      {isError && !report ? (
        <Result
          status="error"
          title="Не удалось получить статус системы"
          subTitle="Сервис мониторинга недоступен или вернул ошибку."
          extra={
            <Button type="primary" onClick={() => refetch()}>
              Повторить
            </Button>
          }
        />
      ) : (
        <Card>
          {/* Сбой фонового опроса при наличии данных — не прячем последний снимок, помечаем устаревшим. */}
          {isError ? (
            <Alert
              style={{ marginBottom: 16 }}
              showIcon
              type="warning"
              message="Не удалось обновить статус"
              description={`Показаны последние данные от ${formatMoscowDateTime(new Date(dataUpdatedAt).toISOString(), 'HH:mm')}.`}
              action={
                <Button size="small" onClick={() => refetch()}>
                  Повторить
                </Button>
              }
            />
          ) : (
            report && (
              <Alert
                style={{ marginBottom: 16 }}
                showIcon
                type={overallAlertType(report.status)}
                message={`Общий статус: ${healthMeta(report.status).label}`}
                description={`Проверка заняла ${report.totalDuration.toFixed(0)} мс · обновлено в ${formatMoscowDateTime(new Date(dataUpdatedAt).toISOString(), 'HH:mm')}`}
              />
            )
          )}
          <Table<HealthCheck>
            columns={columns}
            dataSource={report?.checks || []}
            rowKey="name"
            loading={isLoading}
            pagination={false}
            size="small"
          />
        </Card>
      )}
    </div>
  );
}
