import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button, Space, Popconfirm, Tooltip, App } from 'antd';
import {
  CheckOutlined,
  StopOutlined,
  CalendarOutlined,
  ClockCircleOutlined,
  DeleteOutlined,
  BranchesOutlined,
  AuditOutlined,
  ScheduleOutlined,
  ExperimentOutlined,
} from '@ant-design/icons';
import { useAuthStore } from '../../stores/authStore';
import {
  useCancelTask,
  useDeleteTask,
  useConfirmPsiDates,
} from '../../hooks/useTasks';
import { getApiErrorMessage } from '../../utils/apiError';
import type { TaskDetailDto } from '../../api/types';
import EditTaskDatesModal from './EditTaskDatesModal';
import EditDesiredWindowModal from './EditDesiredWindowModal';
import ReviewCommentsModal from './ReviewCommentsModal';
import ProposePsiDatesModal from './ProposePsiDatesModal';
import PsiDecisionModal from './PsiDecisionModal';
import ValidationActionButtons from './ValidationActionButtons';

interface TaskActionsProps {
  task: TaskDetailDto;
  onRefresh: () => void;
}

export default function TaskActions({ task, onRefresh }: TaskActionsProps) {
  const { message } = App.useApp();
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);

  const cancelTask = useCancelTask();
  const deleteTask = useDeleteTask();
  const confirmPsiDates = useConfirmPsiDates();

  const [datesOpen, setDatesOpen] = useState(false);
  const [windowOpen, setWindowOpen] = useState(false);
  const [reviewOpen, setReviewOpen] = useState(false);
  const [psiDatesOpen, setPsiDatesOpen] = useState(false);
  const [psiDecisionOpen, setPsiDecisionOpen] = useState(false);

  if (!user) return null;

  const isMpOrAdmin = user.role === 'MP' || user.role === 'Admin';
  const isAdmin = user.role === 'Admin';
  const isRpOwner = user.role === 'RP' && user.id === task.contractOwnerId;
  const canManage = isMpOrAdmin || isRpOwner;

  const { status } = task;

  const handleCancel = async () => {
    try {
      await cancelTask.mutateAsync(task.id);
      message.success('Задача отменена');
      onRefresh();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка отмены задачи'));
    }
  };

  const handleDelete = async () => {
    try {
      await deleteTask.mutateAsync(task.id);
      message.success('Задача удалена');
      navigate(-1);
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка удаления задачи'));
    }
  };

  const handleCreateRework = () => {
    const params = new URLSearchParams({
      parentTaskId: task.id,
      stageId: task.stageId,
      contractNumber: task.contractNumber,
    });
    navigate(`/calendar?${params.toString()}`);
  };

  const handleConfirmPsiDates = async () => {
    try {
      await confirmPsiDates.mutateAsync(task.id);
      message.success('Даты ПСИ согласованы, назначена подзадача ПСИ');
      onRefresh();
    } catch (error) {
      message.error(getApiErrorMessage(error, 'Ошибка согласования дат ПСИ'));
    }
  };

  const mutableStatuses = ['PendingValidation', 'ValidationRejected', 'Approved', 'Validated', 'Active'];
  const isMutable = mutableStatuses.includes(status);
  const canModify = canManage && isMutable && !(isRpOwner && status === 'Active');

  // Стадия ПСИ: РП-владелец/МП/Админ предлагают даты (PsiPendingPlanning или повторно до согласования);
  // любой МП/Админ согласует; решение проводит валидатор задачи (исполнитель ПСИ-подзадачи) или Админ.
  const canProposePsiDates = canManage && (status === 'PsiPendingPlanning' || status === 'PsiDatesPendingValidation');
  const canConfirmPsiDates = isMpOrAdmin && status === 'PsiDatesPendingValidation';
  const psiSubTask = task.subTasks?.find((st) => st.role === 'MP' && st.status === 'Pending');
  const canDecidePsi =
    status === 'PsiScheduled' && !!psiSubTask &&
    (user.role === 'Admin' || user.id === task.validatedById);
  // Сдвигать даты можно только когда они уже назначены (после согласования МП).
  const hasDates = !!task.plannedStartDate && !!task.plannedEndDate;

  return (
    <>
      <Space wrap>
        <ValidationActionButtons task={task} onRefresh={onRefresh} />

        {/* Отменить — РП/МП/Админ, изменяемые статусы (РП — кроме Active) */}
        {canModify && (
          <Popconfirm
            title="Отменить задачу?"
            description="Задача будет переведена в статус 'Отменена'"
            onConfirm={handleCancel}
            okText="Отменить"
            cancelText="Нет"
          >
            <Tooltip title="Прекратить задачу — статус «Отменена», слоты освобождаются; запись остаётся в истории">
              <Button icon={<StopOutlined />} loading={cancelTask.isPending}>
                Отменить
              </Button>
            </Tooltip>
          </Popconfirm>
        )}

        {/* Сдвинуть даты — РП/МП/Админ, только когда даты уже назначены */}
        {canModify && hasDates && (
          <Tooltip title="Перенести назначенные даты приёмки на другие числа">
            <Button
              icon={<CalendarOutlined />}
              onClick={() => setDatesOpen(true)}
            >
              Сдвинуть даты
            </Button>
          </Tooltip>
        )}

        {/* Изменить пожелание — только РП-владелец (МП назначает даты на календаре при согласовании) */}
        {isRpOwner && (status === 'PendingValidation' || status === 'ValidationRejected') && (
          <Tooltip title="Изменить или убрать желаемое окно приёмки (пожелание для менеджера)">
            <Button
              icon={<ClockCircleOutlined />}
              onClick={() => setWindowOpen(true)}
            >
              Изменить пожелание
            </Button>
          </Tooltip>
        )}

        {/* Удалить — только Админ, изменяемые статусы */}
        {isAdmin && isMutable && (
          <Popconfirm
            title="Удалить задачу?"
            description="Это действие необратимо"
            onConfirm={handleDelete}
            okText="Удалить"
            cancelText="Нет"
          >
            <Tooltip title="Безвозвратно удалить задачу из системы (доступно только администратору)">
              <Button danger icon={<DeleteOutlined />} loading={deleteTask.isPending}>
                Удалить
              </Button>
            </Tooltip>
          </Popconfirm>
        )}

        {/* Проверить замечания (легитимность) — МП/Админ, только CommentsReview */}
        {isMpOrAdmin && status === 'CommentsReview' && (
          <Tooltip title="Проверить замечания исполнителей — снять нелегитимные или подтвердить">
            <Button
              type="primary"
              icon={<AuditOutlined />}
              onClick={() => setReviewOpen(true)}
            >
              Проверить замечания
            </Button>
          </Tooltip>
        )}

        {/* Отправить на доработку — РП-владелец/МП/Админ, только на хвосте цепочки (круг ещё не создан) */}
        {(isRpOwner || isMpOrAdmin) && status === 'HasComments' && !task.childTaskId && (
          <Tooltip title="Создать круг доработки по замечаниям и отправить менеджеру на проверку">
            <Button
              type="primary"
              icon={<BranchesOutlined />}
              onClick={handleCreateRework}
            >
              Отправить на доработку
            </Button>
          </Tooltip>
        )}

        {/* Предложить даты ПСИ — РП-владелец/МП/Админ, в стадии планирования ПСИ */}
        {canProposePsiDates && (
          <Tooltip title="Предложить или изменить даты приёмо-сдаточных испытаний (ПСИ)">
            <Button
              type={status === 'PsiPendingPlanning' ? 'primary' : 'default'}
              icon={<ScheduleOutlined />}
              onClick={() => setPsiDatesOpen(true)}
            >
              {status === 'PsiPendingPlanning' ? 'Предложить даты ПСИ' : 'Изменить даты ПСИ'}
            </Button>
          </Tooltip>
        )}

        {/* Согласовать даты ПСИ — МП/Админ, только PsiDatesPendingValidation */}
        {canConfirmPsiDates && (
          <Popconfirm
            title="Согласовать даты ПСИ?"
            description="Будет создана подзадача ПСИ для валидатора задачи."
            onConfirm={handleConfirmPsiDates}
            okText="Согласовать"
            cancelText="Нет"
          >
            <Tooltip title="Согласовать предложенные даты ПСИ — создаётся подзадача испытаний у валидатора">
              <Button type="primary" icon={<CheckOutlined />} loading={confirmPsiDates.isPending}>
                Согласовать даты ПСИ
              </Button>
            </Tooltip>
          </Popconfirm>
        )}

        {/* Решение по ПСИ — валидатор задачи/Админ, только PsiScheduled */}
        {canDecidePsi && (
          <Tooltip title="Вынести решение по итогам приёмо-сдаточных испытаний">
            <Button
              type="primary"
              icon={<ExperimentOutlined />}
              onClick={() => setPsiDecisionOpen(true)}
            >
              Решение по ПСИ
            </Button>
          </Tooltip>
        )}
      </Space>

      <EditDesiredWindowModal
        open={windowOpen}
        taskId={task.id}
        currentStart={task.desiredStartDate}
        currentEnd={task.desiredEndDate}
        onClose={() => {
          setWindowOpen(false);
          onRefresh();
        }}
      />

      {hasDates && (
        <EditTaskDatesModal
          open={datesOpen}
          taskId={task.id}
          currentStart={task.plannedStartDate!}
          currentEnd={task.plannedEndDate!}
          onClose={() => {
            setDatesOpen(false);
            onRefresh();
          }}
        />
      )}

      <ReviewCommentsModal
        open={reviewOpen}
        taskId={task.id}
        onClose={() => {
          setReviewOpen(false);
          onRefresh();
        }}
      />

      <ProposePsiDatesModal
        open={psiDatesOpen}
        taskId={task.id}
        currentStart={task.psiStartDate}
        currentEnd={task.psiEndDate}
        onClose={() => {
          setPsiDatesOpen(false);
          onRefresh();
        }}
      />

      {psiSubTask && (
        <PsiDecisionModal
          open={psiDecisionOpen}
          psiSubTaskId={psiSubTask.id}
          onClose={() => {
            setPsiDecisionOpen(false);
            onRefresh();
          }}
        />
      )}
    </>
  );
}
