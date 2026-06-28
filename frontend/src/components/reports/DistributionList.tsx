import { Progress, Typography, Empty } from 'antd';

const { Text } = Typography;

interface DistributionListProps {
  title: string;
  // Ключ → количество. Распределение, непригодное для крупного KPI-Statistic.
  data: Record<string, number> | undefined;
  // Локализация ключей (статус/тип/роль); для уже читаемых ключей (ФИО) не задаётся.
  labelMap?: Record<string, string>;
}

// Компактное распределение «ключ → значение» с мини-баром доли от максимума.
export default function DistributionList({ title, data, labelMap }: DistributionListProps) {
  const entries = Object.entries(data ?? {}).sort(([, a], [, b]) => b - a);
  const max = entries.reduce((m, [, v]) => Math.max(m, v), 0) || 1;

  return (
    <>
      <Text type="secondary" style={{ display: 'block', marginBottom: 12 }}>
        {title}
      </Text>
      {entries.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Нет данных" />
      ) : (
        entries.map(([key, value]) => (
          <div key={key} style={{ marginBottom: 8 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8, fontSize: 13 }}>
              <Text ellipsis={{ tooltip: labelMap?.[key] ?? key }}>{labelMap?.[key] ?? key}</Text>
              <Text strong className="num-tabular">
                {value}
              </Text>
            </div>
            <Progress percent={(value / max) * 100} showInfo={false} size="small" />
          </div>
        ))
      )}
    </>
  );
}
