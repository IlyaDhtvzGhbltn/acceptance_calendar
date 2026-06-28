import { Breadcrumb, Typography, Flex } from 'antd';
import { Link } from 'react-router-dom';
import type { ReactNode } from 'react';

const { Title } = Typography;

export interface Crumb {
  title: ReactNode;
  to?: string; // ссылка-сегмент; последний сегмент обычно без `to`
}

interface PageHeaderProps {
  title: ReactNode;
  // Сегменты крошек после корня; «Дашборд» добавляется автоматически (объём P1-1).
  breadcrumb?: Crumb[];
  status?: ReactNode; // тег статуса сущности рядом с заголовком
  actions?: ReactNode; // тулбар действий справа
}

const ROOT_CRUMB: Crumb = { title: 'Дашборд', to: '/dashboard' };

export default function PageHeader({ title, breadcrumb, status, actions }: PageHeaderProps) {
  const crumbs = breadcrumb ? [ROOT_CRUMB, ...breadcrumb] : undefined;

  return (
    <div style={{ marginBottom: 16 }}>
      {crumbs && (
        <Breadcrumb
          style={{ marginBottom: 8 }}
          items={crumbs.map((c) => ({
            title: c.to ? <Link to={c.to}>{c.title}</Link> : c.title,
          }))}
        />
      )}
      <Flex align="center" justify="space-between" gap={16} wrap="wrap">
        <Flex align="center" gap={8} style={{ minWidth: 0 }}>
          <Title level={3} style={{ margin: 0 }}>
            {title}
          </Title>
          {status}
        </Flex>
        {actions}
      </Flex>
    </div>
  );
}
