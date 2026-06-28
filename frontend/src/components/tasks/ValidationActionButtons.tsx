import { useState } from 'react';
import { Button, Tooltip } from 'antd';
import { CheckOutlined, CloseOutlined, ReloadOutlined } from '@ant-design/icons';
import { useAuthStore } from '../../stores/authStore';
import type { TaskDetailDto } from '../../api/types';
import ApproveTaskModal from './ApproveTaskModal';
import RejectTaskModal from './RejectTaskModal';
import ResubmitTaskModal from './ResubmitTaskModal';

interface ValidationActionButtonsProps {
  task: TaskDetailDto;
  onRefresh: () => void;
}

// Кнопки круга согласования (Согласовать/Отклонить/Переотправить) + их модалки — общий блок
// для карточки задачи (TaskActions) и вкладки «Валидация» (ValidationThread). Возвращает фрагмент
// без обёртки-Space — вызывающий встраивает кнопки в свой ряд.
export default function ValidationActionButtons({ task, onRefresh }: ValidationActionButtonsProps) {
  const user = useAuthStore((s) => s.user);
  const [approveOpen, setApproveOpen] = useState(false);
  const [rejectOpen, setRejectOpen] = useState(false);
  const [resubmitOpen, setResubmitOpen] = useState(false);

  if (!user) return null;

  const isMpOrAdmin = user.role === 'MP' || user.role === 'Admin';
  const isRpOwner = user.role === 'RP' && user.id === task.contractOwnerId;
  const { status } = task;

  return (
    <>
      {isMpOrAdmin && status === 'PendingValidation' && (
        <Tooltip title="Подтвердить заявку РП и назначить плановые даты приёмки">
          <Button type="primary" icon={<CheckOutlined />} onClick={() => setApproveOpen(true)}>
            Согласовать
          </Button>
        </Tooltip>
      )}

      {isMpOrAdmin && status === 'PendingValidation' && (
        <Tooltip title="Вернуть заявку РП на доработку с указанием причины (задача не закрывается)">
          <Button danger icon={<CloseOutlined />} onClick={() => setRejectOpen(true)}>
            Отклонить
          </Button>
        </Tooltip>
      )}

      {isRpOwner && status === 'ValidationRejected' && (
        <Tooltip title="Отправить исправленную задачу менеджеру на повторную проверку">
          <Button icon={<ReloadOutlined />} onClick={() => setResubmitOpen(true)}>
            Переотправить
          </Button>
        </Tooltip>
      )}

      <ApproveTaskModal
        open={approveOpen}
        taskId={task.id}
        contractNumber={task.contractNumber}
        initialStartDate={task.plannedStartDate}
        initialEndDate={task.plannedEndDate}
        desiredStartDate={task.desiredStartDate}
        desiredEndDate={task.desiredEndDate}
        onClose={() => {
          setApproveOpen(false);
          onRefresh();
        }}
      />
      <RejectTaskModal
        open={rejectOpen}
        taskId={task.id}
        onClose={() => {
          setRejectOpen(false);
          onRefresh();
        }}
      />
      <ResubmitTaskModal
        open={resubmitOpen}
        taskId={task.id}
        contractKind={task.contractKind}
        onClose={() => {
          setResubmitOpen(false);
          onRefresh();
        }}
      />
    </>
  );
}
