import { useState } from 'react';
import { Button } from 'antd';
import { PlusOutlined } from '@ant-design/icons';
import TaskBoardView from '../components/tasks/TaskBoardView';
import CreateTaskModal from '../components/calendar/CreateTaskModal';
import { useAuthStore } from '../stores/authStore';
import PageHeader from '../components/common/PageHeader';

export default function TasksPage() {
  const user = useAuthStore((s) => s.user);
  const [createOpen, setCreateOpen] = useState(false);

  const canCreate = user?.role === 'RP' || user?.role === 'MP' || user?.role === 'Admin';

  return (
    <div className="num-tabular">
      <PageHeader
        title="Реестр задач"
        breadcrumb={[{ title: 'Реестр задач' }]}
        actions={
          canCreate && (
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
              Создать задачу
            </Button>
          )
        }
      />
      <TaskBoardView />
      <CreateTaskModal open={createOpen} onClose={() => setCreateOpen(false)} />
    </div>
  );
}
