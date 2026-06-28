import { useMemo, useCallback } from 'react';
import { useQuery } from '@tanstack/react-query';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import { getCalendarSlots, getCalendarView, getDesiredWindows, getPsiWindows, getContractInfoByTask } from '../api/calendar';
import { queryKeys } from '../constants/queryKeys';
import { useAuthStore } from '../stores/authStore';

export function useCalendarSlots(params: { from: string; to: string }) {
  return useQuery({
    queryKey: [...queryKeys.calendar.slots, params.from, params.to],
    queryFn: () => getCalendarSlots(params),
    enabled: !!params.from && !!params.to,
  });
}

export function useCalendarView(params: { from: string; to: string }) {
  return useQuery({
    queryKey: [...queryKeys.calendar.view, params.from, params.to],
    queryFn: () => getCalendarView(params),
    enabled: !!params.from && !!params.to,
  });
}

export function useCalendarWishes(params: { from: string; to: string }) {
  return useQuery({
    queryKey: [...queryKeys.calendar.wishes, params.from, params.to],
    queryFn: () => getDesiredWindows(params),
    enabled: !!params.from && !!params.to,
  });
}

export function useCalendarPsiWindows(params: { from: string; to: string }) {
  return useQuery({
    queryKey: [...queryKeys.calendar.psiWindows, params.from, params.to],
    queryFn: () => getPsiWindows(params),
    enabled: !!params.from && !!params.to,
  });
}

export function useContractInfoByTask(taskId: string | null) {
  return useQuery({
    queryKey: [...queryKeys.calendar.contractInfo, taskId],
    queryFn: () => getContractInfoByTask(taskId!),
    enabled: !!taskId,
  });
}

export function useNonWorkingDays(referenceDate?: string) {
  const { from, to } = useMemo(() => {
    const ref = referenceDate ? dayjs(referenceDate) : dayjs();
    return {
      from: ref.subtract(45, 'day').format('YYYY-MM-DD'),
      to: ref.add(45, 'day').format('YYYY-MM-DD'),
    };
  }, [referenceDate]);

  const { data: slotsResponse, isLoading } = useCalendarSlots({ from, to });

  const nonWorkingDays = useMemo(() => {
    const set = new Set<string>();
    if (!slotsResponse?.data) return set;
    const role = useAuthStore.getState().user?.role;
    const isPrivileged = role === 'MP' || role === 'Admin';
    for (const slot of slotsResponse.data) {
      if (slot.status === 'Weekend' || slot.status === 'Holiday') {
        set.add(slot.date);
      } else if (!isPrivileged && (slot.status === 'Blocked' || slot.status === 'Booked')) {
        set.add(slot.date);
      }
    }
    return set;
  }, [slotsResponse]);

  // Дни, занятые буфером ±3 или чужой бронью (Blocked/Booked) — независимо от роли.
  // Для МП/Админа они не блокируют выбор, но используются для мягкого предупреждения о пересечении.
  const bufferDays = useMemo(() => {
    const set = new Set<string>();
    for (const slot of slotsResponse?.data ?? []) {
      if (slot.status === 'Blocked' || slot.status === 'Booked') set.add(slot.date);
    }
    return set;
  }, [slotsResponse]);

  const isDisabledDate = useCallback(
    (current: Dayjs) =>
      current.isBefore(dayjs(), 'day') || nonWorkingDays.has(current.format('YYYY-MM-DD')),
    [nonWorkingDays],
  );

  return { nonWorkingDays, isDisabledDate, bufferDays, isLoading };
}
