import { useQuery } from '@tanstack/react-query';
import { getDashboard } from '../api/dashboard';
import { queryKeys } from '../constants/queryKeys';

export function useDashboard() {
  return useQuery({
    queryKey: queryKeys.dashboard.all,
    queryFn: () => getDashboard(),
    staleTime: 60000,
  });
}
