import { useNavigate } from 'react-router-dom';
import { Row, Col, Button } from 'antd';
import type { DashboardDto } from '../../api/types';
import { dashboardAccent } from '../../constants/labels';
import DashboardStat from './DashboardStat';
import SectionCard from './SectionCard';
import TaskQueueRow from './TaskQueueRow';
import CompactItemRow from './CompactItemRow';

interface Props {
  data: DashboardDto;
}

export default function AdminDashboard({ data }: Props) {
  const navigate = useNavigate();
  const openTask = (id: string) => navigate(`/tasks/${id}`);
  const { stats } = data;

  const validation = data.validationQueue ?? [];
  const distribution = data.approvedAwaitingDistribution ?? [];
  const validationCount = data.validationQueueCount ?? validation.length;
  const distributionCount = data.approvedAwaitingDistributionCount ?? distribution.length;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 20 }}>
      {stats && (
        <Row gutter={[16, 16]}>
          <Col xs={12} sm={8} lg={4}>
            <DashboardStat label="Открытые ГК" value={stats.openContracts} />
          </Col>
          <Col xs={12} sm={8} lg={4}>
            <DashboardStat label="Закрытые ГК" value={stats.closedContracts} />
          </Col>
          <Col xs={12} sm={8} lg={4}>
            <DashboardStat label="Задачи в работе" value={stats.tasksInProgress} />
          </Col>
          <Col xs={12} sm={8} lg={4}>
            <DashboardStat label="Завершённые задачи" value={stats.completedTasks} />
          </Col>
          <Col xs={12} sm={8} lg={4}>
            <DashboardStat label="Ср. раундов доработки" value={stats.avgReworkRounds} precision={1} />
          </Col>
        </Row>
      )}

      <Row gutter={[16, 16]} align="top">
        <Col xs={24} xl={15}>
          <SectionCard
            color={dashboardAccent.validations}
            title="Очередь валидаций"
            count={validationCount}
            divider
            isEmpty={validation.length === 0}
            emptyText="Очередь пуста"
            action={
              <Button type="link" style={{ padding: 0 }} onClick={() => navigate('/validation-queue')}>
                К очереди →
              </Button>
            }
          >
            {validation.map((t) => (
              <TaskQueueRow key={t.id} item={t} onOpen={openTask} />
            ))}
          </SectionCard>
        </Col>

        <Col xs={24} xl={9}>
          <SectionCard
            compact
            color={dashboardAccent.distribution}
            title="Ожидают раздачи"
            count={distributionCount}
            bodyPadding="0 18px 14px"
            isEmpty={distribution.length === 0}
            emptyText="Нет задач, ожидающих раздачи"
          >
            {distribution.map((t) => (
              <CompactItemRow key={t.id} title={t.contractNumber} description={t.stageName} onClick={() => openTask(t.id)} />
            ))}
          </SectionCard>
        </Col>
      </Row>
    </div>
  );
}
