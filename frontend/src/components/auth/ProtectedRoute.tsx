import { Navigate, Outlet } from 'react-router-dom';
import { Spin, Result } from 'antd';
import { useAuthStore } from '../../stores/authStore';
import type { UserRole } from '../../api/types';

interface ProtectedRouteProps {
  roles?: UserRole[];
}

export default function ProtectedRoute({ roles }: ProtectedRouteProps) {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const isLoading = useAuthStore((s) => s.isLoading);
  const userRole = useAuthStore((s) => s.user?.role);

  if (isLoading) {
    return (
      <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '100vh' }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  if (roles && userRole && !roles.includes(userRole)) {
    return <Result status="403" title="Доступ запрещён" subTitle="У вас нет прав для просмотра этой страницы." />;
  }

  return <Outlet />;
}
