import { useMemo, useState } from 'react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Layout, Menu, Avatar, Dropdown, Typography, theme } from 'antd';
import {
  DashboardOutlined,
  FolderOutlined,
  CalendarOutlined,
  AuditOutlined,
  FileTextOutlined,
  BellOutlined,
  TeamOutlined,
  BarChartOutlined,
  CheckSquareOutlined,
  UnorderedListOutlined,
  ProfileOutlined,
  ProjectOutlined,
  UserOutlined,
  HeartOutlined,
  LogoutOutlined,
} from '@ant-design/icons';
import type { MenuProps } from 'antd';
import { useAuthStore } from '../../stores/authStore';
import { menuItemsByRole } from '../../constants/labels';
import { resolveActiveMenuKey } from '../../utils/menu';
import NotificationBell from './NotificationBell';
import GlobalSearch from './GlobalSearch';

const { Sider, Header, Content } = Layout;
const { Text } = Typography;

const iconMap: Record<string, React.ReactNode> = {
  DashboardOutlined: <DashboardOutlined />,
  FolderOutlined: <FolderOutlined />,
  CalendarOutlined: <CalendarOutlined />,
  AuditOutlined: <AuditOutlined />,
  FileTextOutlined: <FileTextOutlined />,
  BellOutlined: <BellOutlined />,
  TeamOutlined: <TeamOutlined />,
  BarChartOutlined: <BarChartOutlined />,
  CheckSquareOutlined: <CheckSquareOutlined />,
  UnorderedListOutlined: <UnorderedListOutlined />,
  ProfileOutlined: <ProfileOutlined />,
  ProjectOutlined: <ProjectOutlined />,
};

export default function AppLayout() {
  const [collapsed, setCollapsed] = useState(false);
  const navigate = useNavigate();
  const location = useLocation();
  const user = useAuthStore((s) => s.user);
  const logout = useAuthStore((s) => s.logout);
  const { token: themeToken } = theme.useToken();

  const siderMenuItems: MenuProps['items'] = useMemo(() => {
    if (!user) return [];
    return menuItemsByRole[user.role].map((item) => ({
      key: item.path,
      icon: iconMap[item.icon],
      label: item.label,
    }));
  }, [user]);

  const activeMenuKey = useMemo(() => {
    if (!user) return undefined;
    return resolveActiveMenuKey(
      location.pathname,
      menuItemsByRole[user.role].map((item) => item.path),
    );
  }, [user, location.pathname]);

  const handleMenuClick: MenuProps['onClick'] = ({ key }) => {
    navigate(key);
  };

  const getInitials = (fullName: string) => {
    if (!fullName) return '?';
    return fullName
      .split(' ')
      .filter(Boolean)
      .map((n) => n[0])
      .join('')
      .toUpperCase()
      .slice(0, 2);
  };

  const userMenuItems: MenuProps['items'] = [
    { key: 'profile', icon: <UserOutlined />, label: 'Профиль' },
    ...(user?.role === 'Admin'
      ? [{ key: 'health', icon: <HeartOutlined />, label: 'Состояние системы' }]
      : []),
    { type: 'divider' as const },
    { key: 'logout', icon: <LogoutOutlined />, label: 'Выход', danger: true },
  ];

  const handleUserMenuClick: MenuProps['onClick'] = ({ key }) => {
    if (key === 'logout') {
      logout();
      navigate('/login');
    } else if (key === 'profile') {
      navigate('/profile');
    } else if (key === 'health') {
      navigate('/health');
    }
  };

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Sider
        collapsible
        collapsed={collapsed}
        onCollapse={setCollapsed}
        breakpoint="lg"
        style={{ borderRight: `1px solid ${themeToken.colorBorderSecondary}` }}
      >
        <div
          style={{
            height: 48,
            margin: 16,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            overflow: 'hidden',
          }}
        >
          <Text strong style={{ color: themeToken.colorTextLightSolid, whiteSpace: 'nowrap' }}>
            {collapsed ? 'СУП' : 'Система приёмок'}
          </Text>
        </div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={activeMenuKey ? [activeMenuKey] : []}
          items={siderMenuItems}
          onClick={handleMenuClick}
        />
      </Sider>
      <Layout>
        <Header
          style={{
            padding: '0 24px',
            background: themeToken.colorBgContainer,
            display: 'flex',
            alignItems: 'center',
            gap: 16,
            borderBottom: `1px solid ${themeToken.colorBorderSecondary}`,
          }}
        >
          <GlobalSearch />
          <div style={{ marginLeft: 'auto', display: 'flex', alignItems: 'center', gap: 16 }}>
            <NotificationBell />
            <Dropdown menu={{ items: userMenuItems, onClick: handleUserMenuClick }} trigger={['click']}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
                <Avatar style={{ backgroundColor: themeToken.colorPrimary }}>
                  {user ? getInitials(user.fullName) : '?'}
                </Avatar>
                <Text>{user?.fullName}</Text>
              </div>
            </Dropdown>
          </div>
        </Header>
        <Content style={{ margin: 24 }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  );
}
