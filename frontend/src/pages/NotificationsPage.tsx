import { useState } from 'react';
import { Typography, Badge, Button, Switch, Space, Spin, Pagination, Empty, App } from 'antd';
import {
  FileTextOutlined,
  TeamOutlined,
  FlagOutlined,
  FolderOutlined,
  ClockCircleOutlined,
} from '@ant-design/icons';
import { formatDistanceToNow } from 'date-fns';
import { ru } from 'date-fns/locale';
import { useNotifications, useMarkAsRead, useMarkAllAsRead } from '../hooks/useNotifications';
import { notificationKindLabels } from '../constants/labels';
import type { NotificationDto } from '../api/types';
import SimpleListItem from '../components/common/SimpleListItem';
import PageHeader from '../components/common/PageHeader';
import AsyncBoundary from '../components/common/AsyncBoundary';

const KIND_ICON_MAP: Record<string, React.ReactNode> = {
  Task: <FileTextOutlined />,
  SubTask: <TeamOutlined />,
  Stage: <FlagOutlined />,
  Contract: <FolderOutlined />,
  Reminder: <ClockCircleOutlined />,
};

function getKindIcon(kind: string): React.ReactNode {
  for (const [prefix, icon] of Object.entries(KIND_ICON_MAP)) {
    if (kind.startsWith(prefix)) return icon;
  }
  return <FileTextOutlined />;
}

export default function NotificationsPage() {
  const { message } = App.useApp();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [unreadOnly, setUnreadOnly] = useState(false);

  const { data, isLoading, isError, refetch } = useNotifications({ page, pageSize, unreadOnly });
  const markAsRead = useMarkAsRead();
  const markAllAsRead = useMarkAllAsRead();

  const paged = data?.data;
  const items = paged?.items ?? [];

  const handleMarkAllAsRead = async () => {
    try {
      await markAllAsRead.mutateAsync();
      message.success('Все уведомления прочитаны');
    } catch {
      message.error('Не удалось отметить уведомления');
    }
  };

  const handleClick = (item: NotificationDto) => {
    if (!item.readAt) {
      markAsRead.mutate(item.id);
    }
  };

  return (
    <div>
      <PageHeader title="Уведомления" breadcrumb={[{ title: 'Уведомления' }]} />

      <Space style={{ marginBottom: 16 }}>
        <Switch
          checked={unreadOnly}
          onChange={setUnreadOnly}
          checkedChildren="Только непрочитанные"
          unCheckedChildren="Все"
        />
        <Button onClick={handleMarkAllAsRead} loading={markAllAsRead.isPending}>
          Прочитать все
        </Button>
      </Space>

      <AsyncBoundary isError={isError} onRetry={refetch} errorTitle="Не удалось загрузить уведомления">
        <Spin spinning={isLoading}>
          {items.length === 0 && !isLoading ? (
            <Empty description="Нет уведомлений" />
          ) : (
            <div>
              {items.map((item) => (
                <SimpleListItem
                  key={item.id}
                  onClick={() => handleClick(item)}
                  avatar={
                    <Badge dot={!item.readAt} offset={[-2, 2]}>
                      <span style={{ fontSize: 20 }}>{getKindIcon(item.kind)}</span>
                    </Badge>
                  }
                  title={notificationKindLabels[item.kind] ?? item.kind}
                  description={
                    <Space orientation="vertical" size={0}>
                      <span>{item.payload}</span>
                      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                        {formatDistanceToNow(new Date(item.createdAt), {
                          addSuffix: true,
                          locale: ru,
                        })}
                      </Typography.Text>
                    </Space>
                  }
                />
              ))}
            </div>
          )}
          {(paged?.totalCount ?? 0) > 0 && (
            <Pagination
              current={paged?.page ?? page}
              pageSize={paged?.pageSize ?? pageSize}
              total={paged?.totalCount ?? 0}
              onChange={(p, ps) => {
                setPage(p);
                setPageSize(ps);
              }}
              showSizeChanger
              style={{ marginTop: 16, textAlign: 'right' }}
            />
          )}
        </Spin>
      </AsyncBoundary>
    </div>
  );
}
