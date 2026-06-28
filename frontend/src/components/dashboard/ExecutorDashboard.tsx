import { useNavigate } from 'react-router-dom';
import { Row, Col, Tag } from 'antd';
import type { DashboardDto } from '../../api/types';
import { dashboardAccent, subTaskRoleLabels } from '../../constants/labels';
import { tintedTagStyle } from '../../theme/statusTag';
import DashboardStat from './DashboardStat';
import SectionCard from './SectionCard';
import CompactItemRow from './CompactItemRow';

interface Props {
  data: DashboardDto;
}

export default function ExecutorDashboard({ data }: Props) {
  const navigate = useNavigate();
  const subtasks = data.myPendingSubTasks ?? [];

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 20 }}>
      <Row gutter={[16, 16]}>
        <Col xs={12} lg={6}>
          <DashboardStat label="Мои подзадачи" value={subtasks.length} color={dashboardAccent.subtasks} note={subtasks.length ? undefined : 'пусто'} />
        </Col>
      </Row>

      <SectionCard
        color={dashboardAccent.subtasks}
        title="Мои ожидающие подзадачи"
        count={subtasks.length}
        bodyPadding="2px 18px 14px"
        isEmpty={subtasks.length === 0}
        emptyText="Нет ожидающих подзадач"
      >
        {subtasks.map((s) => (
          <CompactItemRow
            key={s.id}
            title={`${s.contractNumber} — ${s.systemName}`}
            description={s.title}
            extra={<Tag style={tintedTagStyle(dashboardAccent.subtasks)}>{subTaskRoleLabels[s.role] ?? s.role}</Tag>}
            onClick={() => navigate(`/tasks/${s.taskId}`)}
          />
        ))}
      </SectionCard>
    </div>
  );
}
