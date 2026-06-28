import dayjs from 'dayjs';
import { Spin, Typography } from 'antd';
import { useDashboard } from '../hooks/useDashboard';
import { useAuthStore } from '../stores/authStore';
import PageHeader from '../components/common/PageHeader';
import RPDashboard from '../components/dashboard/RPDashboard';
import MPDashboard from '../components/dashboard/MPDashboard';
import ExecutorDashboard from '../components/dashboard/ExecutorDashboard';
import AdminDashboard from '../components/dashboard/AdminDashboard';

const { Text } = Typography;

export default function DashboardPage() {
  const user = useAuthStore((s) => s.user);
  const { data: response, isLoading } = useDashboard();

  if (isLoading) {
    return <Spin size="large" style={{ display: 'block', marginTop: 100 }} />;
  }

  const dashboard = response?.data;

  if (!dashboard) {
    return <Text type="secondary">Не удалось загрузить данные дашборда</Text>;
  }

  const renderDashboard = () => {
    switch (user?.role) {
      case 'RP':
        return <RPDashboard data={dashboard} />;
      case 'MP':
        return <MPDashboard data={dashboard} />;
      case 'SRE':
      case 'Analyst':
      case 'ReleaseManager':
        return <ExecutorDashboard data={dashboard} />;
      case 'Admin':
        return <AdminDashboard data={dashboard} />;
      default:
        return <Text type="secondary">Дашборд для вашей роли недоступен</Text>;
    }
  };

  const dateLabel = dayjs().format('dddd, D MMMM YYYY');

  return (
    <div className="num-tabular">
      <PageHeader
        title="Дашборд"
        status={
          <Text type="secondary" style={{ fontSize: 13 }}>
            {dateLabel.charAt(0).toUpperCase() + dateLabel.slice(1)}
          </Text>
        }
      />
      {renderDashboard()}
    </div>
  );
}
