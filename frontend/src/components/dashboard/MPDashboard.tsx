import { useNavigate } from 'react-router-dom';
import { Row, Col, Button } from 'antd';
import type { DashboardDto } from '../../api/types';
import { dashboardAccent } from '../../constants/labels';
import { isOverdue } from '../../utils/dateUtils';
import DashboardStat from './DashboardStat';
import SectionCard from './SectionCard';
import TaskQueueRow from './TaskQueueRow';
import CompactItemRow from './CompactItemRow';

interface Props {
  data: DashboardDto;
}

export default function MPDashboard({ data }: Props) {
  const navigate = useNavigate();
  const openTask = (id: string) => navigate(`/tasks/${id}`);

  const validation = data.validationQueue ?? [];
  const distribution = data.approvedAwaitingDistribution ?? [];
  const comments = data.commentsReviewQueue ?? [];
  const psi = data.psiQueue ?? [];

  const validationCount = data.validationQueueCount ?? validation.length;
  const distributionCount = data.approvedAwaitingDistributionCount ?? distribution.length;
  const commentsCount = data.commentsReviewQueueCount ?? comments.length;
  const psiCount = data.psiQueueCount ?? psi.length;

  const overdueCount = validation.filter((t) => isOverdue(t.plannedEndDate)).length;

  const secondary = [
    { key: 'dist', title: 'Ожидают раздачи', color: dashboardAccent.distribution, count: distributionCount, items: distribution },
    { key: 'comments', title: 'Проверка замечаний', color: dashboardAccent.comments, count: commentsCount, items: comments },
    { key: 'psi', title: 'ПСИ', color: dashboardAccent.psi, count: psiCount, items: psi },
  ];

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 20 }}>
      <Row gutter={[16, 16]}>
        <Col xs={12} lg={6}>
          <DashboardStat
            label="Очередь валидаций"
            value={validationCount}
            color={dashboardAccent.validations}
            note={overdueCount ? `${overdueCount} просрочено` : validationCount ? undefined : 'пусто'}
            noteTone={overdueCount ? 'danger' : 'muted'}
            onClick={() => navigate('/validation-queue')}
          />
        </Col>
        <Col xs={12} lg={6}>
          <DashboardStat label="Ожидают раздачи" value={distributionCount} color={dashboardAccent.distribution} note={distributionCount ? undefined : 'пусто'} />
        </Col>
        <Col xs={12} lg={6}>
          <DashboardStat label="Проверка замечаний" value={commentsCount} color={dashboardAccent.comments} note={commentsCount ? undefined : 'пусто'} />
        </Col>
        <Col xs={12} lg={6}>
          <DashboardStat label="ПСИ" value={psiCount} color={dashboardAccent.psi} note={psiCount ? undefined : 'пусто'} />
        </Col>
      </Row>

      <Row gutter={[16, 16]} align="top">
        <Col xs={24} xl={15}>
          <SectionCard
            color={dashboardAccent.validations}
            title="Очередь валидаций"
            count={validationCount}
            divider
            isEmpty={validation.length === 0}
            emptyText="Очередь пуста — все задачи обработаны 🎉"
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
          <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
            {secondary.map((s) => (
              <SectionCard
                key={s.key}
                compact
                color={s.color}
                title={s.title}
                count={s.count}
                bodyPadding="0 18px 14px"
                isEmpty={s.items.length === 0}
                emptyText="Нет задач"
              >
                {s.items.map((t) => (
                  <CompactItemRow key={t.id} title={t.contractNumber} description={t.stageName} onClick={() => openTask(t.id)} />
                ))}
              </SectionCard>
            ))}
          </div>
        </Col>
      </Row>
    </div>
  );
}
