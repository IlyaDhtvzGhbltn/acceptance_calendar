import { useEffect } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClientProvider } from '@tanstack/react-query';
import { ReactQueryDevtools } from '@tanstack/react-query-devtools';
import { ConfigProvider, App as AntApp, Spin } from 'antd';
import ruRU from 'antd/locale/ru_RU';
import dayjs from 'dayjs';
import 'dayjs/locale/ru';
dayjs.locale('ru');
import { queryClient } from './queryClient';
import { antdTheme } from './theme/antdTheme';
import { setQueryErrorNotifier } from './utils/queryErrorNotifier';
import { useAuthStore } from './stores/authStore';
import ProtectedRoute from './components/auth/ProtectedRoute';
import AppLayout from './components/layout/AppLayout';
import LoginPage from './pages/LoginPage';
import ProfilePage from './pages/ProfilePage';
import HealthPage from './pages/HealthPage';
import DashboardPage from './pages/DashboardPage';
import UsersPage from './pages/UsersPage';
import ContractsListPage from './pages/ContractsListPage';
import NewContractPage from './pages/NewContractPage';
import ContractDetailPage from './pages/ContractDetailPage';
import StageDetailPage from './pages/StageDetailPage';
import CalendarPage from './pages/CalendarPage';
import TaskCardPage from './pages/TaskCardPage';
import MySubTasksPage from './pages/MySubTasksPage';
import ValidationQueuePage from './pages/ValidationQueuePage';
import SubTaskTemplatesPage from './pages/SubTaskTemplatesPage';
import DocumentTypesPage from './pages/DocumentTypesPage';
import NotificationsPage from './pages/NotificationsPage';
import ReportsPage from './pages/ReportsPage';
import TasksPage from './pages/TasksPage';
import RoadmapPage from './pages/RoadmapPage';

function AppRoutes() {
  const { isLoading, initialize } = useAuthStore();
  const { message } = AntApp.useApp();

  useEffect(() => {
    initialize();
  }, [initialize]);

  useEffect(() => {
    setQueryErrorNotifier(message);
  }, [message]);

  if (isLoading) {
    return (
      <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '100vh' }}>
        <Spin size="large" />
      </div>
    );
  }

  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />

      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/" element={<Navigate to="/dashboard" replace />} />
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/profile" element={<ProfilePage />} />

          <Route element={<ProtectedRoute roles={['Admin']} />}>
            <Route path="/users" element={<UsersPage />} />
            <Route path="/health" element={<HealthPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['RP', 'MP', 'Admin']} />}>
            <Route path="/contracts" element={<ContractsListPage />} />
            <Route path="/contracts/new" element={<NewContractPage />} />
            <Route path="/roadmap" element={<RoadmapPage />} />
          </Route>

          <Route path="/contracts/:id" element={<ContractDetailPage />} />
          <Route path="/stages/:id" element={<StageDetailPage />} />
          <Route path="/calendar" element={<CalendarPage />} />
          <Route path="/tasks" element={<TasksPage />} />
          <Route path="/tasks/:id" element={<TaskCardPage />} />
          <Route path="/notifications" element={<NotificationsPage />} />

          <Route element={<ProtectedRoute roles={['SRE', 'Analyst', 'ReleaseManager']} />}>
            <Route path="/my-subtasks" element={<MySubTasksPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['MP', 'Admin']} />}>
            <Route path="/validation-queue" element={<ValidationQueuePage />} />
            <Route path="/subtask-templates" element={<SubTaskTemplatesPage />} />
            <Route path="/document-types" element={<DocumentTypesPage />} />
            <Route path="/reports" element={<ReportsPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

function App() {
  return (
    <ConfigProvider locale={ruRU} theme={antdTheme}>
      <AntApp style={{ height: '100%' }}>
        <QueryClientProvider client={queryClient}>
          <BrowserRouter>
            <AppRoutes />
          </BrowserRouter>
          <ReactQueryDevtools initialIsOpen={false} />
        </QueryClientProvider>
      </AntApp>
    </ConfigProvider>
  );
}

export default App;
