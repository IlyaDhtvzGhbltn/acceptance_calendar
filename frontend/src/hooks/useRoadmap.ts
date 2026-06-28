import { useQuery } from '@tanstack/react-query';
import { getRoadmap } from '../api/roadmap';
import { queryKeys } from '../constants/queryKeys';

export function useRoadmap() {
  return useQuery({
    queryKey: queryKeys.roadmap.all,
    queryFn: getRoadmap,
    staleTime: 60_000,
  });
}
