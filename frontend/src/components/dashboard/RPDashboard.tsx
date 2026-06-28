import { useNavigate } from 'react-router-dom';
import { Row, Col, Button } from 'antd';
import type { DashboardDto } from '../../api/types';
import { contractKindLabels, dashboardAccent } from '../../constants/labels';
import DashboardStat from './DashboardStat';
import SectionCard from './SectionCard';
import TaskQueueRow from './TaskQueueRow';
import CompactItemRow from './CompactItemRow';

interface Props {
  data: DashboardDto;
}

export default function RPDashboard({ data }: Props) {
  const navigate = useNavigate();
  const openTask = (id: string) => navigate(`/tasks/${id}`);

  const contracts = data.myContracts ?? [];
  const upcoming = data.upcomingTasks ?? [];
  const rejected = data.rejectedTasks ?? [];
  const comments = data.openComments ?? [];
  const minor = data.openMinorComments ?? [];

  const rejectedCount = data.rejectedTasksCount ?? rejected.length;
  const minorCount = data.openMinorCommentsCount ?? minor.length;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 20 }}>
      <Row gutter={[16, 16]}>
        <Col xs={12} lg={6}>
          <DashboardStat label="Мои контракты" value={contracts.length} color={dashboardAccent.contracts} note={contracts.length ? undefined : 'пусто'} />
        </Col>
        <Col xs={12} lg={6}>
          <DashboardStat label="Ближайшие задачи" value={upcoming.length} color={dashboardAccent.upcoming} note={upcoming.length ? undefined : 'пусто'} />
        </Col>
        <Col xs={12} lg={6}>
          <DashboardStat label="Отклонённые" value={rejectedCount} color={dashboardAccent.rejected} note={rejectedCount ? undefined : 'пусто'} noteTone={rejectedCount ? 'danger' : 'muted'} />
        </Col>
        <Col xs={12} lg={6}>
          <DashboardStat label="Мелкие замечания" value={minorCount} color={dashboardAccent.minorComments} note={minorCount ? undefined : 'пусто'} />
        </Col>
      </Row>

      <Row gutter={[16, 16]} align="top">
        <Col xs={24} xl={15}>
          <SectionCard
            color={dashboardAccent.upcoming}
            title="Ближайшие задачи"
            count={upcoming.length}
            divider
            isEmpty={upcoming.length === 0}
            emptyText="Нет ближайших задач"
            action={
              <Button type="link" style={{ padding: 0 }} onClick={() => navigate('/calendar')}>
                В календарь →
              </Button>
            }
          >
            {upcoming.map((t) => (
              <TaskQueueRow key={t.id} item={t} onOpen={openTask} showStatus={false} />
            ))}
          </SectionCard>
        </Col>

        <Col xs={24} xl={9}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
            <SectionCard compact color={dashboardAccent.contracts} title="Мои контракты" count={contracts.length} bodyPadding="0 18px 14px" isEmpty={contracts.length === 0} emptyText="Нет контрактов">
              {contracts.map((c) => (
                <CompactItemRow
                  key={c.id}
                  title={c.number}
                  description={`${c.systemName} — ${contractKindLabels[c.kind] ?? c.kind}`}
                  onClick={() => navigate(`/contracts/${c.id}`)}
                />
              ))}
            </SectionCard>

            <SectionCard compact color={dashboardAccent.rejected} title="Отклонённые задачи" count={rejectedCount} bodyPadding="0 18px 14px" isEmpty={rejected.length === 0} emptyText="Нет отклонённых задач">
              {rejected.map((t) => (
                <CompactItemRow key={t.id} title={t.contractNumber} description={t.rejectionComment || t.stageName} onClick={() => openTask(t.id)} />
              ))}
            </SectionCard>

            <SectionCard compact color={dashboardAccent.comments} title="Открытые замечания" count={comments.length} bodyPadding="0 18px 14px" isEmpty={comments.length === 0} emptyText="Нет открытых замечаний">
              {comments.map((t) => (
                <CompactItemRow key={t.id} title={t.contractNumber} description={t.stageName} onClick={() => openTask(t.id)} />
              ))}
            </SectionCard>

            <SectionCard compact color={dashboardAccent.minorComments} title="Незакрытые мелкие замечания" count={minorCount} bodyPadding="0 18px 14px" isEmpty={minor.length === 0} emptyText="Нет незакрытых мелких замечаний">
              {minor.map((t) => (
                <CompactItemRow key={t.id} title={t.contractNumber} description={t.stageName} onClick={() => openTask(t.id)} />
              ))}
            </SectionCard>
          </div>
        </Col>
      </Row>
    </div>
  );
}
