import { useQuery } from '@tanstack/react-query';
import { getReport } from '../api/reports';
import { queryKeys } from '../constants/queryKeys';

export function useReport(params?: { dateFrom?: string; dateTo?: string }) {
  return useQuery({
    queryKey: [...queryKeys.reports.all, params],
    queryFn: () => getReport(params ?? {}),
  });
}
