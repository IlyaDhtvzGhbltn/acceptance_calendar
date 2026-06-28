import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import type { EventClickArg } from '@fullcalendar/core';
import { useAuthStore } from '../../stores/authStore';
import AvailabilityCalendar from './AvailabilityCalendar';
import ContractInfoModal from './ContractInfoModal';

interface CalendarViewProps {
  // Клик по пустому дню — открыть создание задачи (управляется страницей). Не задан → клик неактивен.
  onDateClick?: (dateStr: string) => void;
}

export default function CalendarView({ onDateClick }: CalendarViewProps) {
  const navigate = useNavigate();
  const [contractInfoTaskId, setContractInfoTaskId] = useState<string | null>(null);

  const handleEventClick = (taskId: string, arg: EventClickArg) => {
    const user = useAuthStore.getState().user;
    // РП по чужой задаче видит только инфо о контракте, не карточку.
    if (user?.role === 'RP' && !arg.event.extendedProps.isOwner) {
      setContractInfoTaskId(taskId);
      return;
    }
    navigate(`/tasks/${taskId}`);
  };

  return (
    <>
      <AvailabilityCalendar onEventClick={handleEventClick} onDateClick={onDateClick} height="auto" />
      <ContractInfoModal
        open={contractInfoTaskId !== null}
        taskId={contractInfoTaskId}
        onClose={() => setContractInfoTaskId(null)}
      />
    </>
  );
}
