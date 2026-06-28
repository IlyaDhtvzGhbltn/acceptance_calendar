import { useEffect, useState } from 'react';
import { useParams, Link, useLocation, useNavigate } from 'react-router-dom';
import {
  Tabs,
  Descriptions,
  Tag,
  Alert,
  Timeline,
  Typography,
  Table,
  Button,
  Popconfirm,
  Space,
  Tooltip,
  App,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { useTask } from '../hooks/useTasks';
import { useAuthStore } from '../stores/authStore';
import { formatDate, formatMoscowDateTime, getMoscowToday } from '../utils/dateUtils';
import DetailQueryBoundary from '../components/common/DetailQueryBoundary';
import {
  subTaskRoleLabels,
  subTaskSeverityLabels,
  subTaskSeverityColors,
} from '../constants/labels';
import { tintedTagStyle } from '../theme/statusTag';
import { status } from '../theme/tokens';
import { EditOutlined, DeleteOutlined, PlusOutlined, DownloadOutlined } from '@ant-design/icons';
import { downloadFile } from '../utils/downloadFile';
import TaskStatusTag from '../components/tasks/TaskStatusTag';
import SubTaskStatusTag from '../components/tasks/SubTaskStatusTag';
import TaskActions from '../components/tasks/TaskActions';
import TaskChainSteps from '../components/tasks/TaskChainSteps';
import SubTaskDecisionModal from '../components/tasks/SubTaskDecisionModal';
import MinorRemediationRpForm from '../components/tasks/MinorRemediationRpForm';
import MinorRemediationConfirm from '../components/tasks/MinorRemediationConfirm';
import MinorRemediationMpDecision from '../components/tasks/MinorRemediationMpDecision';
import AddSubTaskModal from '../components/tasks/AddSubTaskModal';
import ReassignSubTaskModal from '../components/tasks/ReassignSubTaskModal';
import EventTimeline from '../components/common/EventTimeline';
import PageHeader from '../components/common/PageHeader';
import AttachmentsPanel from '../components/attachments/AttachmentsPanel';
import TaskFilesPanel from '../components/attachments/TaskFilesPanel';
import ValidationThread from '../components/tasks/ValidationThread';
import TaskStatusBanner from '../components/tasks/TaskStatusBanner';
import SubTaskAssignmentEditor from '../components/tasks/subtaskAssignment/SubTaskAssignmentEditor';
import SubTaskGantt from '../components/tasks/subtaskGantt/SubTaskGantt';
import { useDeleteSubTask } from '../hooks/useSubTasks';
import type { SubTaskDto } from '../api/types';

const { Title, Text } = Typography;

export default function TaskCardPage() {
  const { message } = App.useApp();
  const { id } = useParams<{ id: string }>();
  const location = useLocation();
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);
  const { data, isLoading, error, refetch } = useTask(id ?? '');

  const [addSubTaskOpen, setAddSubTaskOpen] = useState(false);
  const [reassignSubTask, setReassignSubTask] = useState<SubTaskDto | null>(null);
  const [decisionSubTask, setDecisionSubTask] = useState<SubTaskDto | null>(null);
  const deleteSubTask = useDeleteSubTask();

  const handleDownloadLinked = async (id: string, name: string) => {
    try {
      await downloadFile(id, name);
    } catch {
      message.error('Ошибка скачивания файла');
    }
  };

  // Переход с кнопки согласования открывает карточку сразу в режиме раздачи (autoOpenSubTasks).
  // Переход из «Мои подзадачи» открывает лишь вкладку подзадач без режима раздачи (openSubTasksTab).
  // Начальные значения задаём в useState (без setState в эффекте); эффект лишь очищает state.
  const navState = location.state as { autoOpenSubTasks?: boolean; openSubTasksTab?: boolean } | null;
  const [autoOpenSubTasks] = useState(() => !!navState?.autoOpenSubTasks);
  const [openSubTasksTab] = useState(() => !!navState?.openSubTasksTab);
  const [editAssignment, setEditAssignment] = useState(autoOpenSubTasks);
  const [activeTab, setActiveTab] = useState(
    autoOpenSubTasks || openSubTasksTab ? 'subtasks' : 'info',
  );

  useEffect(() => {
    if (autoOpenSubTasks || openSubTasksTab) {
      navigate(location.pathname, { replace: true, state: {} });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  if (isLoading || error || !data?.data) {
    return (
      <DetailQueryBoundary
        isLoading={isLoading}
        error={error}
        notFoundTitle="Задача не найдена"
        accessSubtitle="У вас нет прав для просмотра этой задачи"
        errorSubtitle="Не удалось загрузить данные задачи"
      />
    );
  }
  const task = data.data;

  const isMpOrAdmin = user?.role === 'MP' || user?.role === 'Admin';
  const isAdmin = user?.role === 'Admin';
  // Лид раздаёт работу внутри своей роли: может сменить исполнителя подзадачи этой роли.
  const isRoleLead = (role: string) => !!user?.isLead && user?.role === role;

  // Файлы задачи: РП-владелец ГК, МП и Админ загружают.
  const canUploadTaskFiles =
    isMpOrAdmin || (user?.role === 'RP' && user.id === task.contractOwnerId);

  // Удаление: МП/Админ всегда; РП-владелец — только пока задача не согласована (до Approve).
  const canDeleteTaskFiles =
    isMpOrAdmin || (user?.role === 'RP' && user.id === task.contractOwnerId && !task.isFinalDate);

  const canViewSubTasks =
    isMpOrAdmin ||
    user?.role === 'SRE' ||
    user?.role === 'Analyst' ||
    user?.role === 'ReleaseManager';

  const isRpOwner = user?.role === 'RP' && user.id === task.contractOwnerId;
  // Исполнитель (автор замечаний) видит тред доработки read-only, если назначен на подзадачу.
  const isExecutor =
    user?.role === 'SRE' || user?.role === 'Analyst' || user?.role === 'ReleaseManager';

  // Незакрытые мелкие замечания (приёмка-с-замечаниями): РП видит их в comments, МП/исполнитель —
  // в subTasks (для пользователя заполнен один источник). Баннер «этап принят с замечаниями» уместен,
  // только если приёмка состоялась: задача Completed либо вошла в ПСИ-фазу. Скрываем на CommentsReview
  // (RemediationState=Open, но этап не принят) и для снятого МП замечания (status=Approved).
  const stageAcceptedWithRemarks =
    task.status === 'Completed' ||
    task.status === 'PsiPendingPlanning' ||
    task.status === 'PsiDatesPendingValidation' ||
    task.status === 'PsiScheduled';
  const isOpenMinor = (x: { severity: string | null; remediationState: string | null }) =>
    x.severity === 'Minor' && !!x.remediationState && x.remediationState !== 'Accepted';
  const openMinorCount = stageAcceptedWithRemarks
    ? (task.comments ?? []).filter(isOpenMinor).length +
      (task.subTasks ?? []).filter((st) => st.status === 'HasComments' && isOpenMinor(st)).length
    : 0;

  const today = getMoscowToday();

  const subTaskColumns: ColumnsType<SubTaskDto> = [
    {
      title: 'Роль',
      dataIndex: 'role',
      key: 'role',
      width: 160,
      render: (role: string) => (
        <Tag>{subTaskRoleLabels[role] || role}</Tag>
      ),
    },
    {
      title: 'Исполнитель',
      dataIndex: 'assigneeName',
      key: 'assigneeName',
    },
    {
      title: 'Задание',
      dataIndex: 'title',
      key: 'title',
    },
    {
      title: 'Статус',
      dataIndex: 'status',
      key: 'status',
      width: 150,
      render: (status: string) => <SubTaskStatusTag status={status} />,
    },
    {
      title: 'Срок',
      key: 'deadline',
      width: 180,
      render: (_: unknown, record: SubTaskDto) => {
        if (!record.deadline) return '—';
        // Период начало–конец (если задано начало); просрочка — по концу у незакрытой подзадачи.
        const overdue = record.status === 'Pending' && record.deadline < today;
        const text = record.startDate
          ? `${formatDate(record.startDate)} – ${formatDate(record.deadline)}`
          : formatDate(record.deadline);
        return overdue ? <Tag style={tintedTagStyle(status.red)}>{text}</Tag> : <span>{text}</span>;
      },
    },
    {
      title: 'Замечания',
      key: 'comment',
      render: (_: unknown, record: SubTaskDto) => {
        if (!record.comment) return '—';
        return (
          <Space orientation="vertical" size={2}>
            <Space size="small" wrap>
              {record.severity && (
                <Tag style={tintedTagStyle(subTaskSeverityColors[record.severity])}>
                  {subTaskSeverityLabels[record.severity] || record.severity}
                </Tag>
              )}
              <span>{record.comment}</span>
            </Space>
            {record.dismissalReason && (
              <Text type="secondary" style={{ fontSize: 12 }}>
                Снято МП: {record.dismissalReason}
              </Text>
            )}
          </Space>
        );
      },
    },
    {
      title: 'Решение принято',
      key: 'decided',
      width: 200,
      render: (_: unknown, record: SubTaskDto) =>
        record.decidedByName
          ? `${record.decidedByName} (${record.decidedAt ? formatMoscowDateTime(record.decidedAt) : ''})`
          : '—',
    },
    ...(isMpOrAdmin || (task.subTasks ?? []).some((st) => isRoleLead(st.role)) ? [{
      title: 'Действия',
      key: 'actions',
      width: 100,
      render: (_: unknown, record: SubTaskDto) => (
        <Space size="small">
          {record.status === 'Pending' && (isMpOrAdmin || isRoleLead(record.role)) && (
            <Tooltip title="Сменить исполнителя">
              <Button type="text" size="small" icon={<EditOutlined />} onClick={() => setReassignSubTask(record)} />
            </Tooltip>
          )}
          {isMpOrAdmin && (
            <Popconfirm title="Удалить подзадачу?" onConfirm={() => deleteSubTask.mutate(record.id)}>
              <Tooltip title="Удалить">
                <Button type="text" size="small" danger icon={<DeleteOutlined />} />
              </Tooltip>
            </Popconfirm>
          )}
        </Space>
      ),
    }] : []),
  ];

  const tabItems = [
    {
      key: 'info',
      label: 'Информация',
      children: (
        <div>
          <Descriptions bordered size="small" column={{ xs: 1, md: 2 }} style={{ marginBottom: 24 }}>
            <Descriptions.Item label="ГК номер">
              <Link to={`/contracts/${task.contractId}`}>{task.contractNumber}</Link>
            </Descriptions.Item>
            <Descriptions.Item label="Система">{task.systemName}</Descriptions.Item>
            <Descriptions.Item label="Этап">{task.stageName}</Descriptions.Item>
            {task.plannedStartDate && task.plannedEndDate && (
              <Descriptions.Item label="Плановые даты">
                {formatDate(task.plannedStartDate)} — {formatDate(task.plannedEndDate)}
              </Descriptions.Item>
            )}
            {task.desiredStartDate && task.desiredEndDate && (
              <Descriptions.Item label="Желаемое окно (пожелание РП)">
                {formatDate(task.desiredStartDate)} — {formatDate(task.desiredEndDate)}
              </Descriptions.Item>
            )}
            {task.actualEndDate && (
              <Descriptions.Item label="Фактическая дата окончания">
                {formatDate(task.actualEndDate)}
              </Descriptions.Item>
            )}
            {task.psiStartDate && task.psiEndDate && (
              <Descriptions.Item label="Даты ПСИ">
                {formatDate(task.psiStartDate)} — {formatDate(task.psiEndDate)}
                {task.isPsiRound && ' (допоказ)'}
              </Descriptions.Item>
            )}
            {task.psiRecordLink && (
              <Descriptions.Item label="Запись ПСИ">
                <a href={task.psiRecordLink} target="_blank" rel="noreferrer">
                  {task.psiRecordLink}
                </a>
              </Descriptions.Item>
            )}
            <Descriptions.Item label="Статус">
              <TaskStatusTag status={task.status} />
            </Descriptions.Item>
            <Descriptions.Item label="Финальная дата">
              {task.isFinalDate ? 'Да' : 'Нет'}
            </Descriptions.Item>
            {task.validatedByName && (
              <Descriptions.Item label="Валидировал">
                {task.validatedByName}
                {task.validatedAt && ` (${formatMoscowDateTime(task.validatedAt)})`}
              </Descriptions.Item>
            )}
            <Descriptions.Item label="Создал">
              {task.createdByName} ({formatMoscowDateTime(task.createdAt)})
            </Descriptions.Item>
          </Descriptions>

          {task.status === 'ValidationRejected' && task.rejectionComment && (
            <Alert
              type="error"
              showIcon
              message="Задача отклонена"
              description={task.rejectionComment}
              style={{ marginBottom: 24 }}
            />
          )}

          {task.comments && task.comments.length > 0 && (
            <div style={{ marginBottom: 24 }}>
              <Title level={5}>Замечания</Title>
              <Timeline
                items={task.comments.map((c, i) => ({
                  key: i,
                  content: (
                    <>
                      <Text strong>
                        {subTaskRoleLabels[c.role] || c.role} — {c.assigneeName}
                      </Text>
                      {c.severity && (
                        <Tag style={{ ...tintedTagStyle(subTaskSeverityColors[c.severity]), marginLeft: 8 }}>
                          {subTaskSeverityLabels[c.severity] || c.severity}
                        </Tag>
                      )}
                      <br />
                      <Text>{c.comment}</Text>
                      {c.remediationState && (
                        <MinorRemediationRpForm
                          subTaskId={c.subTaskId}
                          remediationState={c.remediationState}
                          remediationResponse={c.remediationResponse}
                          canAnswer={isRpOwner}
                        />
                      )}
                    </>
                  ),
                }))}
              />
            </div>
          )}

          <TaskChainSteps chain={task.chain} />

          <TaskActions task={task} onRefresh={refetch} />
        </div>
      ),
    },
    {
      key: 'files',
      label: 'Файлы',
      children: (
        <div>
          <TaskFilesPanel
            taskId={task.id}
            contractKind={task.contractKind}
            canUpload={canUploadTaskFiles}
            canDelete={canDeleteTaskFiles}
            canSetDocumentType={isMpOrAdmin}
          />
        </div>
      ),
    },
    ...(canViewSubTasks
      ? [
          {
            key: 'subtasks',
            label: 'Подзадачи',
            children: editAssignment ? (
              <SubTaskAssignmentEditor
                task={task}
                onExit={() => { setEditAssignment(false); refetch(); }}
              />
            ) : (
              <div>
                {isMpOrAdmin && (task.status === 'Approved' || task.status === 'Validated' || task.status === 'Active') && (
                  <Space style={{ marginBottom: 16 }}>
                    <Button type="primary" icon={<EditOutlined />} onClick={() => setEditAssignment(true)}>
                      Редактировать раздачу
                    </Button>
                    {(task.status === 'Validated' || task.status === 'Active') && (
                      <Button icon={<PlusOutlined />} onClick={() => setAddSubTaskOpen(true)}>
                        Добавить подзадачу
                      </Button>
                    )}
                  </Space>
                )}
                <SubTaskGantt
                  subTasks={task.subTasks ?? []}
                  plannedStartDate={task.plannedStartDate}
                  plannedEndDate={task.plannedEndDate}
                  today={today}
                />
                <Table<SubTaskDto>
                  columns={subTaskColumns}
                  dataSource={task.subTasks ?? []}
                  rowKey="id"
                  size="small"
                  pagination={false}
                  onRow={(record) => {
                    const isMyPending =
                      record.status === 'Pending' && user?.id === record.assigneeId;
                    return {
                      onClick: (e) => {
                        if (!isMyPending) return;
                        // Не перехватываем клик по стрелке разворота и интерактивным элементам строки.
                        const t = e.target as HTMLElement;
                        if (
                          t.closest('.ant-table-row-expand-icon-cell') ||
                          t.closest('.ant-table-row-expand-icon') ||
                          t.closest('button') ||
                          t.closest('a') ||
                          t.closest('.ant-popconfirm')
                        )
                          return;
                        setDecisionSubTask(record);
                      },
                      style: isMyPending ? { cursor: 'pointer' } : undefined,
                    };
                  }}
                  expandable={{
                    expandedRowRender: (record: SubTaskDto) => {
                      const canViewFiles = isMpOrAdmin || user?.id === record.assigneeId;

                      return (
                        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
                          {record.previousComment && (
                            <Alert
                              type="warning"
                              showIcon
                              message="Причина доработки"
                              description={record.previousComment}
                            />
                          )}
                          {record.history.length > 0 && (
                            <div>
                              <Text strong>История проверок</Text>
                              <Timeline
                                style={{ marginTop: 8 }}
                                items={record.history.map((h) => ({
                                  color:
                                    h.severity === 'Critical'
                                      ? 'red'
                                      : h.severity === 'Minor'
                                        ? 'orange'
                                        : 'green',
                                  children: (
                                    <div>
                                      <Space wrap>
                                        {h.reworkLabel && <Tag>{h.reworkLabel}</Tag>}
                                        <SubTaskStatusTag status={h.status} />
                                        {h.severity && (
                                          <Tag style={tintedTagStyle(subTaskSeverityColors[h.severity])}>
                                            {subTaskSeverityLabels[h.severity] ?? h.severity}
                                          </Tag>
                                        )}
                                      </Space>
                                      {h.comment && <div style={{ marginTop: 4 }}>{h.comment}</div>}
                                      {h.dismissalReason && (
                                        <div style={{ marginTop: 4 }}>
                                          <Text type="secondary">Снято: {h.dismissalReason}</Text>
                                        </div>
                                      )}
                                      {h.decidedByName && (
                                        <div style={{ marginTop: 4 }}>
                                          <Text type="secondary">
                                            {h.decidedByName}
                                            {h.decidedAt ? `, ${formatMoscowDateTime(h.decidedAt)}` : ''}
                                          </Text>
                                        </div>
                                      )}
                                      {h.attachments.length > 0 && (
                                        <div style={{ marginTop: 4 }}>
                                          {h.attachments.map((a) => (
                                            <Button
                                              key={a.id}
                                              type="link"
                                              size="small"
                                              icon={<DownloadOutlined />}
                                              onClick={() => handleDownloadLinked(a.id, a.originalName)}
                                            >
                                              {a.originalName}
                                            </Button>
                                          ))}
                                        </div>
                                      )}
                                    </div>
                                  ),
                                }))}
                              />
                            </div>
                          )}
                          {record.severity === 'Minor' && record.remediationState && (
                            <>
                              {isMpOrAdmin ? (
                                // МП/Админ: приёмка/отклонение устранения (финальный шаг).
                                <MinorRemediationMpDecision
                                  subTask={record}
                                  canDecide={isMpOrAdmin}
                                  onSuccess={refetch}
                                />
                              ) : (
                                // Исполнитель-автор: подтверждение устранения.
                                <MinorRemediationConfirm
                                  subTask={record}
                                  canConfirm={user?.id === record.assigneeId}
                                  onSuccess={refetch}
                                />
                              )}
                              <div>
                                <Text strong>История устранения</Text>
                                <div style={{ marginTop: 4 }}>
                                  <EventTimeline targetType="SubTask" targetId={record.id} />
                                </div>
                              </div>
                            </>
                          )}
                          {canViewFiles && record.attachments.length > 0 && (
                            <div>
                              <Text strong>Файлы задачи (назначенные)</Text>
                              <div style={{ marginTop: 4 }}>
                                {record.attachments.map((a) => (
                                  <Button
                                    key={a.id}
                                    type="link"
                                    size="small"
                                    icon={<DownloadOutlined />}
                                    onClick={() => handleDownloadLinked(a.id, a.originalName)}
                                  >
                                    {a.originalName}
                                  </Button>
                                ))}
                              </div>
                            </div>
                          )}
                          {canViewFiles && (
                            <div>
                              <Text strong>Файлы подзадачи</Text>
                              <AttachmentsPanel
                                ownerType="SubTask"
                                ownerId={record.id}
                                withKind={false}
                                canUpload={isAdmin}
                                canDelete={isMpOrAdmin}
                              />
                            </div>
                          )}
                        </div>
                      );
                    },
                    rowExpandable: (record: SubTaskDto) =>
                      isMpOrAdmin ||
                      !!record.previousComment ||
                      // История прошлых проверок доступна и для Pending-подзадачи нового круга.
                      record.history.length > 0 ||
                      // Своя Pending-подзадача обслуживается модалкой решения — разворот для неё лишний.
                      (user?.id === record.assigneeId && record.status !== 'Pending'),
                  }}
                />
              </div>
            ),
          },
        ]
      : []),
    ...(isRpOwner ||
    isMpOrAdmin ||
    // Исполнителю — только круг доработки (parentTaskId) и только если у него есть подзадача.
    (isExecutor && !!task.parentTaskId && (task.subTasks?.length ?? 0) > 0)
      ? [
          {
            key: 'validation',
            label: task.parentTaskId ? 'Доработка' : 'Валидация',
            children: <ValidationThread task={task} onRefresh={refetch} />,
          },
        ]
      : []),
    {
      key: 'history',
      label: 'История',
      children: <EventTimeline targetType="Task" targetId={task.id} />,
    },
  ];

  const needsDistribution = isMpOrAdmin && task.status === 'Approved';

  return (
    <div className="num-tabular">
      <PageHeader
        title={`Задача: ${task.contractNumber} / ${task.stageName}`}
        breadcrumb={[
          { title: 'Контракты', to: '/contracts' },
          { title: `Контракт ${task.contractNumber}`, to: `/contracts/${task.contractId}` },
          { title: task.stageName, to: `/stages/${task.stageId}` },
          { title: 'Задача' },
        ]}
        status={<TaskStatusTag status={task.status} />}
      />
      <TaskStatusBanner status={task.status} />
      {needsDistribution && (
        <Alert
          type="warning"
          showIcon
          message="Требуется завершить раздачу подзадач"
          description="Задача утверждена и подзадачи созданы. Распределите документы по подзадачам и сохраните раздачу — после этого задача запустится в работу (при наступившей дате начала сразу станет активной)."
          action={
            <Button
              size="small"
              type="primary"
              onClick={() => { setActiveTab('subtasks'); setEditAssignment(true); }}
            >
              Перейти к раздаче
            </Button>
          }
          style={{ marginBottom: 16 }}
        />
      )}
      {openMinorCount > 0 && (
        <Alert
          type="warning"
          showIcon
          message={`Незакрытые мелкие замечания: ${openMinorCount}`}
          description="Этап принят с замечаниями. Требуется закрыть до завершения ГК."
          style={{ marginBottom: 16 }}
        />
      )}
      {isRpOwner && task.status === 'CommentsReview' && (
        <Alert
          type="info"
          showIcon
          message="Замечания на проверке у менеджера"
          description="Все подзадачи решены, по части есть замечания. Менеджер проверяет их легитимность. Доработка или приёмка станут доступны после его решения."
          style={{ marginBottom: 16 }}
        />
      )}
      <Tabs items={tabItems} activeKey={activeTab} onChange={setActiveTab} />
      <AddSubTaskModal
        open={addSubTaskOpen}
        taskId={id!}
        taskPlannedStartDate={task.plannedStartDate}
        taskPlannedEndDate={task.plannedEndDate}
        onClose={() => { setAddSubTaskOpen(false); refetch(); }}
      />
      <ReassignSubTaskModal
        open={!!reassignSubTask}
        subTask={reassignSubTask}
        onClose={() => { setReassignSubTask(null); refetch(); }}
      />
      <SubTaskDecisionModal
        open={!!decisionSubTask}
        subTask={decisionSubTask}
        onDownloadLinked={handleDownloadLinked}
        onClose={() => { setDecisionSubTask(null); refetch(); }}
      />
    </div>
  );
}
