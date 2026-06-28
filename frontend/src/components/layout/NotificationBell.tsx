import { useNavigate } from 'react-router-dom';
import { Badge } from 'antd';
import { BellOutlined } from '@ant-design/icons';
import { useUnreadCount } from '../../hooks/useNotifications';

export default function NotificationBell() {
  const navigate = useNavigate();
  const { data } = useUnreadCount();
  const count = data?.data ?? 0;

  return (
    <Badge count={count} size="small" offset={[-2, 2]}>
      <BellOutlined
        style={{ fontSize: 20, cursor: 'pointer' }}
        onClick={() => navigate('/notifications')}
      />
    </Badge>
  );
}
