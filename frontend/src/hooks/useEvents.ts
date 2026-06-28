import { useQuery } from '@tanstack/react-query';
import { getEvents, getContractEvents } from '../api/events';
import { queryKeys } from '../constants/queryKeys';

export function useEvents(
  params?: { targetType?: string; targetId?: string; page?: number; pageSize?: number },
  enabled = true,
) {
  return useQuery({
    queryKey: [...queryKeys.events.all, params],
    queryFn: () => getEvents(params ?? {}),
    enabled,
  });
}

export function useContractEvents(
  contractId: string,
  params?: { page?: number; pageSize?: number },
) {
  return useQuery({
    queryKey: [...queryKeys.events.all, 'contract', contractId, params],
    queryFn: () => getContractEvents(contractId, params ?? {}),
    enabled: !!contractId,
  });
}
